using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Parameters;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Admin.E2E.RecycleBin;

/// <summary>What the recycle bin tests do with the bin's page and the pages in it (Roadmap R3.22, R3.16 C14, C15).</summary>
public static class BinPage
{
    public const string ContentBin = "/admin/content/recyclebin";

    /// <summary>The link at the foot of the sidebar.</summary>
    public static ILocator Link(IPage page) => page.Locator(".rz-sidebar .zauber-sidebar-foot a.zauber-bin");

    /// <summary>The bin's rows.</summary>
    public static ILocator Rows(IPage page) => page.Locator(".zauber-bin-table tbody tr");

    /// <summary>The row of the item named <paramref name="name"/>.</summary>
    public static ILocator Row(IPage page, string name) =>
        Rows(page).Filter(new LocatorFilterOptions { Has = page.Locator($"a.zauber-bin-link[title=\"{name}\"]") });

    /// <summary>Opens the bin's page and waits until its rows or its empty state are in.</summary>
    public static async Task OpenAsync(IPage page, string path = ContentBin)
    {
        await AdminPage.GotoAsync(page, path);
        await page.Locator(".zauber-bin-table, .zauber-ws .zauber-empty").First.WaitForAsync();
    }

    /// <summary>Opens a row's "…" menu and gives its items as they read.</summary>
    public static async Task<List<string>> OpenRowMenuAsync(IPage page, string name)
    {
        await Row(page, name).Locator(".zauber-bin-act button").ClickAsync();
        return await SidebarTree.MenuItemsAsync(page);
    }

    /// <summary>The confirm open now, once it shows.</summary>
    public static async Task<ILocator> ConfirmAsync(IPage page)
    {
        var confirm = page.Locator(".rz-dialog.zauber-dlg");
        await confirm.WaitForAsync();
        return confirm;
    }

    /// <summary>A page of the test's own, moved to the recycle bin (with the pages below it).</summary>
    public static async Task<ContentItem> BinnedPageAsync(AdminSite site, string name, Guid parentId)
    {
        var item = await site.Data.CreatePageAsync(name, parentId);
        await BinAsync(site, item.Id);
        return item;
    }

    /// <summary>Moves a page to the recycle bin through the service, as the tree's Move to recycle bin does.</summary>
    public static Task BinAsync(AdminSite site, Guid id) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var result = await sp.GetRequiredService<IContentService>().DeleteContentAsync(
                new DeleteContentParameters { ContentId = id, MoveToRecycleBin = true });
            Assert.True(result.Success, string.Join("; ", result.Messages.Select(m => m.Message)));
            return true;
        });

    /// <summary>The page as stored, in the recycle bin too; null when it is gone for good.</summary>
    public static Task<ContentItem?> StoredAsync(AdminSite site, Guid id) =>
        site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IContentService>().GetContentAsync(
            new GetContentParameters { Id = id, IncludeDeleted = true, IncludeUnpublished = true, Cached = false }));

    /// <summary>How many items are at the top of the content recycle bin, as the service has them.</summary>
    public static Task<int> CountAsync(AdminSite site) =>
        site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<IContentService>()
            .GetContentTreeLevelAsync(new ContentTreeLevelParameters { InRecycleBin = true, Take = 1 })).TotalItems);

    /// <summary>Deletes a test's page for good, wherever it is, when it is still stored.</summary>
    public static async Task DeleteAsync(AdminSite site, Guid id)
    {
        if (await StoredAsync(site, id) != null)
        {
            await site.Data.DeletePageAsync(id);
        }
    }

    /// <summary>Waits until <paramref name="condition"/> holds, or fails saying <paramref name="what"/>.</summary>
    public static async Task WaitUntilAsync(Func<Task<bool>> condition, string what)
    {
        for (var tries = 0; tries < 60; tries++)
        {
            if (await condition())
            {
                return;
            }

            await Task.Delay(100);
        }

        Assert.Fail(what);
    }
}
