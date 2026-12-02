using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Admin.E2E.Structure;

/// <summary>
/// The after shots of lane p5c's screens for the lead's before/after pairs (the P4–P7 lane brief): the type Move panel,
/// the delete refusals and confirm, the Export and Import menus and the import panel's states, at 1440×900 in light and
/// dark and at 390 in light, named after the mock-up each matches. Gated: it runs only with <c>ZAUBER_P5C_SHOTS</c> set
/// to the folder to write to.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class TypeFlowsShots(AdminSite site)
{
    private static readonly string? Folder = Environment.GetEnvironmentVariable("ZAUBER_P5C_SHOTS");

    private sealed record Data(ContentType Folder, ContentType Contact, ContentType Article, ContentType Seo,
        ContentType Spare, ContentType News, ContentType Card, List<Guid> Pages, string ArticleJson);

    [Fact]
    public async Task Take_the_after_shots()
    {
        Assert.SkipWhen(string.IsNullOrWhiteSpace(Folder), "Set ZAUBER_P5C_SHOTS to a folder to take lane p5c's shots.");
        Directory.CreateDirectory(Folder!);
        var data = await MakeDataAsync();
        try
        {
            await ShootAsync("t31-a", null, async page =>
            {
                await MenuAsync(page, data.Article.Name!, "Move…");
                var panel = await SidebarTree.PanelAsync(page);
                await panel.Locator($".zauber-tree-name[title=\"{data.Folder.Name}\"]").ClickAsync();
                await Assertions.Expect(panel.Locator(".zauber-flow-status")).ToContainTextAsync("will be moved into");
            });
            await ShootAsync("t32-a", null, page => MenuAsync(page, data.Article.Name!, "Delete"));
            await ShootAsync("t32-b", null, page => MenuAsync(page, data.Folder.Name!, "Delete"));
            await ShootAsync("t32-c", "t32-d", page => MenuAsync(page, "Feature block", "Delete"));
            await ShootAsync("t11-a", null, page => MenuAsync(page, data.Seo.Name!, "Delete"));
            await ShootAsync("t11-b", null, page => MenuAsync(page, data.Spare.Name!, "Delete"));
            await ShootAsync("t36-a", null, async page =>
            {
                await OpenMenuAsync(page, data.Article.Name!);
                await SidebarTree.Menu(page).Locator("[role=menuitem]").Filter(new() { HasText = "Export" }).HoverAsync();
            });
            await ShootAsync("t36-b", null, async page =>
            {
                await OpenCaptionAsync(page);
                await SidebarTree.MenuItemsAsync(page);
            });
            await ShootAsync("t36-c", null, async page => await ImportPanelAsync(page));
            await ShootAsync("t36-d", "t36-g", async page =>
            {
                var panel = await ImportPanelAsync(page);
                await panel.Locator("input[type=file]").SetInputFilesAsync(File("event.json", new ContentTypePackage
                {
                    Type = new ContentTypeExport { Name = "Event", Alias = "event", Icon = "event", AllowAtRoot = true }
                }));
                await Assertions.Expect(panel.Locator(".zauber-picked")).ToHaveCountAsync(1);
            });
            await ShootAsync("t36-e", null, async page =>
            {
                var panel = await ImportPanelAsync(page);
                await panel.Locator("input[type=file]").SetInputFilesAsync(new FilePayload
                {
                    Name = $"{data.Article.Alias}.json", MimeType = "application/json",
                    Buffer = System.Text.Encoding.UTF8.GetBytes(data.ArticleJson)
                });
                await panel.GetByRole(AriaRole.Button, new() { Name = "Import", Exact = true }).ClickAsync();
                await Assertions.Expect(panel.Locator(".zauber-alert-error")).ToHaveCountAsync(1);
            });
            await ShootAsync("t36-f", null, async page =>
            {
                var panel = await ImportPanelAsync(page);
                await panel.Locator("input[type=file]").SetInputFilesAsync(File("event.json", new ContentTypePackage
                {
                    Type = new ContentTypeExport
                    {
                        Name = "Event", Alias = "shotsEvent", Icon = "event", AllowAtRoot = true,
                        CompositionAliases = ["socialSharing"], ParentAlias = "events"
                    }
                }));
                await panel.GetByRole(AriaRole.Button, new() { Name = "Import", Exact = true }).ClickAsync();
                await Assertions.Expect(panel.Locator(".zauber-alert-warning")).ToHaveCountAsync(1);
            }, async () => await DeleteByAliasAsync("shotsEvent"));
        }
        finally
        {
            foreach (var id in data.Pages)
            {
                await site.Data.DeletePageAsync(id);
            }

            await DeleteAsync(data.News.Id, data.Card.Id, data.Seo.Id, data.Spare.Id, data.Contact.Id, data.Folder.Id, data.Article.Id);
        }
    }

    private async Task ShootAsync(string mockup, string? narrowMockup, Func<IPage, Task> scene, Func<Task>? after = null)
    {
        foreach (var (width, height, dark, name) in new[]
                 {
                     (1440, 900, false, $"{mockup}-light"), (1440, 900, true, $"{mockup}-dark"),
                     (390, 844, false, narrowMockup != null ? $"{narrowMockup}-light" : $"{mockup}-390-light")
                 })
        {
            await using var context = await site.NewContextAsync(width, height, dark: dark);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/structure");
            if (width <= 768)
            {
                await AdminPage.OpenSidebarAsync(page);
            }

            await scene(page);
            await page.WaitForFunctionAsync("() => !document.getAnimations().some(a => a.playState === 'running')");
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(Folder!, name + ".png") });
            if (after != null)
            {
                await after();
            }
        }
    }

    private static async Task OpenMenuAsync(IPage page, string name)
    {
        var row = SidebarTree.Row(page, name);
        await row.WaitForAsync();
        await (await SidebarTree.ActionAsync(row, "more")).ClickAsync();
    }

    private static async Task MenuAsync(IPage page, string name, string item)
    {
        await OpenMenuAsync(page, name);
        await SidebarTree.ChooseAsync(page, item);
        if (item == "Delete")
        {
            await page.Locator(".rz-dialog.zauber-dlg .zauber-dlg-btns button").First.WaitForAsync();
        }
        else
        {
            await SidebarTree.PanelAsync(page);
        }
    }

    private static Task OpenCaptionAsync(IPage page) =>
        page.Locator(".rz-sidebar button[aria-label=\"Actions for Content types\"]").ClickAsync();

    private static async Task<ILocator> ImportPanelAsync(IPage page)
    {
        await OpenCaptionAsync(page);
        await SidebarTree.ChooseAsync(page, "Import…");
        return await SidebarTree.PanelAsync(page);
    }

    private static FilePayload File(string name, ContentTypePackage package) => new()
    {
        Name = name, MimeType = "application/json", Buffer = JsonSerializer.SerializeToUtf8Bytes(package)
    };

    private async Task<Data> MakeDataAsync()
    {
        var folder = await SaveAsync(new ContentType { Name = "Shots pages", Alias = "shotsPages", IsFolder = true, Icon = "folder" });
        var contact = await SaveAsync(new ContentType { Name = "Shots contact", Alias = "shotsContact", ParentId = folder.Id, Icon = "mail" });
        var article = await SaveAsync(new ContentType { Name = "Shots article", Alias = "shotsArticle", Icon = "article" });
        var seo = await SaveAsync(new ContentType { Name = "Shots SEO", Alias = "shotsSeo", IsComposition = true, Icon = "travel_explore" });
        var spare = await SaveAsync(new ContentType { Name = "Shots page header", Alias = "shotsPageHeader", IsComposition = true, Icon = "title" });
        var news = await SaveAsync(new ContentType { Name = "Shots news", Alias = "shotsNews", CompositionIds = [seo.Id], Icon = "newspaper" });
        var card = await SaveAsync(new ContentType { Name = "Shots card", Alias = "shotsCard", IsElementType = true, CompositionIds = [seo.Id], Icon = "style" });
        await site.Data.AllowUnderLegalAsync(article.Id);
        var pages = new List<Guid>();
        for (var i = 1; i <= 3; i++)
        {
            pages.Add(await site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<IContentService>().SaveContentAsync(
                new SaveContentParameters
                {
                    Content = new ContentItem
                    {
                        Name = $"Shots article {i}", ContentTypeId = article.Id, ContentTypeAlias = article.Alias,
                        ParentId = site.Data.LegalId, Published = true
                    }
                })).Entity!.Id));
        }

        await site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IContentService>().DeleteContentAsync(
            new DeleteContentParameters { ContentId = pages[2], MoveToRecycleBin = true }));
        var json = await site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IContentService>().ExportContentTypeAsync(article.Alias!));
        return new Data(folder, contact, article, seo, spare, news, card, pages, json!);
    }

    private Task<ContentType> SaveAsync(ContentType type) =>
        site.Data.AsAdministratorAsync(async sp =>
            (await sp.GetRequiredService<IContentService>().SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = type })).Entity!);

    private async Task DeleteAsync(params Guid[] ids)
    {
        foreach (var id in ids)
        {
            await site.Data.AsAdministratorAsync(async sp =>
            {
                await sp.GetRequiredService<IContentService>().DeleteContentTypeAsync(new DeleteContentTypeParameters { ContentTypeId = id });
                return true;
            });
        }
    }

    private async Task DeleteByAliasAsync(string alias)
    {
        var type = await site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<IContentService>()
            .QueryContentTypesAsync(new QueryContentTypesParameters { WhereClause = x => x.Alias == alias })).Items.FirstOrDefault());
        if (type != null)
        {
            await DeleteAsync(type.Id);
        }
    }
}
