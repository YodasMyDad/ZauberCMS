using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.ContextMenus.ContentMenus;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Tests.Infrastructure;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// ZA-378: the content tree's Delete raised the change event itself after the service had raised it, so every
/// content tree and recycle bin in every admin reloaded twice per recycle. The service raises the events; the menu
/// raises none (the media menu was fixed the same way, ZA-013).
/// </summary>
public class DeleteContentMenuTests : IAsyncLifetime
{
    private TestSite _site = null!;
    private ContentType _pageType = null!;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync();
        _pageType = await _site.CreateContentTypeAsync("page");
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task ZA378_recycling_a_page_from_the_tree_raises_the_change_once()
    {
        var page = await _site.CreateContentAsync(_pageType, "About");
        var appState = _site.Services.GetRequiredService<AppState>();
        var changes = 0;
        Task Count(ContentItem? content, string user)
        {
            if (content?.Id == page.Id)
            {
                Interlocked.Increment(ref changes);
            }

            return Task.CompletedTask;
        }

        appState.OnContentChanged += Count;
        try
        {
            using var scope = _site.CreateScope();
            var dialogs = new DialogService(null, null);
            // The person answers Yes
            dialogs.OnOpen += (_, _, _, _) => dialogs.Close(true);
            var menu = new DeleteContentContextMenu(scope.ServiceProvider.GetRequiredService<IContentService>(), dialogs,
                new NotificationService(), scope.ServiceProvider.GetRequiredService<IStringLocalizer<ZauberText>>());

            // The tree hands the node's item in (Radzen's setter is internal)
            var args = new TreeItemContextMenuEventArgs();
            typeof(TreeItemContextMenuEventArgs).GetProperty(nameof(TreeItemContextMenuEventArgs.Value))!.SetValue(args, page);
            await menu.ContextMenuAction(args, new MenuItemEventArgs(), null!, null!, null!);
        }
        finally
        {
            appState.OnContentChanged -= Count;
        }

        Assert.True(await _site.QueryDatabaseAsync(db => Task.FromResult(db.Contents.Single(x => x.Id == page.Id).Deleted)));
        Assert.Equal(1, changes);
    }
}
