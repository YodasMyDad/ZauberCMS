using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.ContextMenus.RecycleBinMenus;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Parameters;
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

    /// <summary>
    /// ZA-781: emptying the content bin was titled "Success", which says nothing of what happened; the title says what
    /// happened to what, the count its one sentence (UI guide §6.7).
    /// </summary>
    [Fact]
    public async Task ZA781_emptying_the_content_bin_says_recycle_bin_emptied_and_how_many()
    {
        var type = await _site.CreateContentTypeAsync("page");
        foreach (var name in new[] { "Old news", "Old offer" })
        {
            var page = await _site.CreateContentAsync(type, name);
            using var binScope = _site.CreateScope();
            var binned = await binScope.ServiceProvider.GetRequiredService<IContentService>()
                .DeleteContentAsync(new DeleteContentParameters { ContentId = page.Id, MoveToRecycleBin = true },
                    TestContext.Current.CancellationToken);
            Assert.True(binned.Success);
        }

        using var scope = _site.CreateScope();
        var services = scope.ServiceProvider;
        var toasts = new NotificationService();
        var dialogs = new DialogService(null, null);
        // The person answers Empty recycle bin
        dialogs.OnOpen += (_, _, _, _) => dialogs.Close(true);
        var menu = new DeleteAllContentContextMenu(services.GetRequiredService<IContentService>(),
            services.GetRequiredService<IMembershipService>(), dialogs, toasts,
            services.GetRequiredService<AppState>(), services.GetRequiredService<IStringLocalizer<ZauberText>>());

        var args = new TreeItemContextMenuEventArgs();
        typeof(TreeItemContextMenuEventArgs).GetProperty(nameof(TreeItemContextMenuEventArgs.Value))!
            .SetValue(args, new TreeStub { Id = Constants.Guids.RecycleBinRootId });
        await menu.ContextMenuAction(args, new MenuItemEventArgs(), null!, new ContextMenuService(null), null!);

        var shown = Assert.Single(toasts.Messages);
        Assert.Equal((NotificationSeverity.Success, "Recycle bin emptied", "Successfully deleted 2 items from the recycle bin."),
            (shown.Severity, shown.Summary, shown.Detail));
    }
}
