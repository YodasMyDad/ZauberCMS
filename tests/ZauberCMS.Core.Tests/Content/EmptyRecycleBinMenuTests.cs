using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.ContextMenus.RecycleBinMenus;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// ZA-780: Empty recycle bin on the content bin when it holds nothing said "Recycle bin emptied", as if it had just
/// deleted something; it says the bin is empty, as the media bin's does (UI redesign R3.2, guide §6.7: a toast says
/// what happened).
/// </summary>
public class EmptyRecycleBinMenuTests : IAsyncLifetime
{
    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync();

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task ZA780_emptying_an_empty_content_bin_says_it_is_empty()
    {
        using var scope = _site.CreateScope();
        var services = scope.ServiceProvider;
        var toasts = new NotificationService();
        var menu = new DeleteAllContentContextMenu(services.GetRequiredService<IContentService>(),
            services.GetRequiredService<IMembershipService>(), new DialogService(null, null), toasts,
            services.GetRequiredService<AppState>(), services.GetRequiredService<IStringLocalizer<ZauberText>>());

        // The tree hands the bin's root node in (Radzen's setter is internal)
        var args = new TreeItemContextMenuEventArgs();
        typeof(TreeItemContextMenuEventArgs).GetProperty(nameof(TreeItemContextMenuEventArgs.Value))!
            .SetValue(args, new TreeStub { Id = Constants.Guids.RecycleBinRootId });
        await menu.ContextMenuAction(args, new MenuItemEventArgs(), null!, new ContextMenuService(null), null!);

        var shown = Assert.Single(toasts.Messages);
        Assert.Equal((NotificationSeverity.Info, "The recycle bin is empty", ""), (shown.Severity, shown.Summary, shown.Detail));
    }
}
