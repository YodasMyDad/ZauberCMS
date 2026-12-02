using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Components.Editors;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Admin.E2E.Structure;

/// <summary>
/// The after shots of lane p5d's screens for the lead's before/after pairs (the P4–P7 lane brief): the type page's
/// Structure and Settings views, a composition's Used by, the new type pages, Create folder, the folder page, a copy
/// and the empty tab's and new property's delete confirms, at 1440×900 in light and dark and at 390 in light, named after
/// the mock-up each matches. Gated: it runs only with <c>ZAUBER_P5D_SHOTS</c> set to the folder to write to.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class TypeStructureShots(AdminSite site)
{
    private static readonly string? Folder = Environment.GetEnvironmentVariable("ZAUBER_P5D_SHOTS");

    private const string NameBox = ".zauber-ws-head input.zauber-name-input";

    private sealed record Data(ContentType Share, ContentType Clash, ContentType Journal, ContentType Article,
        ContentType Quote, ContentType Faq, ContentType Pages, List<Guid> PageIds);

    [Fact]
    public async Task Take_the_after_shots()
    {
        Assert.SkipWhen(string.IsNullOrWhiteSpace(Folder), "Set ZAUBER_P5D_SHOTS to a folder to take lane p5d's shots.");
        Directory.CreateDirectory(Folder!);
        var data = await MakeDataAsync();
        try
        {
            await ShootAsync("t05", $"/admin/structure/updatecontentype/{data.Journal.Id}", page => ViewAsync(page, "Structure"));
            await ShootAsync("t07-a", $"/admin/structure/updatecontentype/{data.Journal.Id}", page => ViewAsync(page, "Settings"));
            await ShootAsync("t07-b", $"/admin/structure/updatecontentype/{data.Faq.Id}", page => ViewAsync(page, "Settings"));
            await ShootAsync("t08-a", $"/admin/structure/updatecontentype/{data.Share.Id}", _ => Task.CompletedTask);
            await ShootAsync("t08-b", $"/admin/structure/updatecontentype/{data.Share.Id}", page => ViewAsync(page, "Settings"));
            await ShootAsync("t30-a", "/admin/structure/createcontentype", page => page.Locator(NameBox).FillAsync("Event"));
            await ShootAsync("t30-b", "/admin/structure/createelementtype", page => page.Locator(NameBox).FillAsync("Quote"));
            await ShootAsync("t30-c", "/admin/structure/createcomposition", page => page.Locator(NameBox).FillAsync("Social sharing"));
            await ShootAsync("t30-d", "/admin/structure", async page =>
            {
                if (await AdminPage.IsNarrowAsync(page))
                {
                    await AdminPage.OpenSidebarAsync(page);
                }

                var row = SidebarTree.Row(page, data.Pages.Name!);
                await row.WaitForAsync();
                await (await SidebarTree.ActionAsync(row, "more")).ClickAsync();
                await SidebarTree.ChooseAsync(page, "Create folder…");
                var panel = await SidebarTree.PanelAsync(page);
                await panel.Locator("input[name=createTypeFolderName]").FillAsync("Campaigns");
            });
            await ShootAsync("t30-e", $"/admin/structure/updatecontentype/{data.Pages.Id}", _ => Task.CompletedTask);
            await ShootAsync("t30-f", $"/admin/structure/copycontentype/{data.Article.Id}", _ => Task.CompletedTask);
            await ShootAsync("t33-a", $"/admin/structure/updatecontentype/{data.Article.Id}", async page =>
            {
                await page.Locator(".zauber-ws-head [role=tab]").Filter(new() { HasText = "Downloads" }).ClickAsync();
                await page.Locator(".zauber-ws-scroll [role=tabpanel]:visible .zauber-empty")
                    .GetByRole(AriaRole.Button, new() { Name = "Delete this tab" }).ClickAsync();
                await page.Locator(".rz-dialog.zauber-dlg .zauber-dlg-btns button").First.WaitForAsync();
            });
            await ShootAsync("t33-b", $"/admin/structure/updatecontentype/{data.Article.Id}", async page =>
            {
                await page.Locator(".zauber-ws-scroll [role=tabpanel]:visible")
                    .GetByRole(AriaRole.Button, new() { Name = "Delete Reading time", Exact = true }).ClickAsync();
                await page.Locator(".rz-dialog.zauber-dlg .zauber-dlg-btns button").First.WaitForAsync();
            });
        }
        finally
        {
            foreach (var id in data.PageIds)
            {
                await site.Data.DeletePageAsync(id);
            }

            await DeleteAsync(data.Journal.Id, data.Article.Id, data.Quote.Id, data.Faq.Id, data.Share.Id, data.Clash.Id,
                data.Pages.Id);
        }
    }

    private async Task ShootAsync(string mockup, string path, Func<IPage, Task> scene)
    {
        foreach (var (width, height, dark, name) in new[]
                 {
                     (1440, 900, false, $"{mockup}-light"), (1440, 900, true, $"{mockup}-dark"), (390, 844, false, $"{mockup}-390-light")
                 })
        {
            await using var context = await site.NewContextAsync(width, height, dark: dark);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, path);
            if (path.Contains("contentype", StringComparison.Ordinal) || path.Contains("createelementtype", StringComparison.Ordinal) ||
                path.Contains("createcomposition", StringComparison.Ordinal))
            {
                await page.Locator(NameBox).WaitForAsync();
            }

            await AdminPage.WaitForLoadedAsync(page);
            await scene(page);
            await page.Mouse.MoveAsync(0, 0);
            await page.WaitForTimeoutAsync(400);
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(Folder!, name + ".png") });
        }
    }

    private static Task ViewAsync(IPage page, string name) =>
        page.Locator(".zauber-ws-head .zauber-viewbar [role=radio]").Filter(new() { HasText = name }).ClickAsync();

    private async Task<Data> MakeDataAsync()
    {
        var text = new TextProperty();
        var shareTab = new Tab { Name = "SEO", SortOrder = 50, IsCompositionTab = true };
        var share = await SaveAsync(new ContentType
        {
            Name = "Shots SEO", Alias = "shotsSeo", Icon = "query_stats", IsComposition = true,
            Description = "Meta title and description for any page type.", Tabs = [shareTab, .. new ContentType().Tabs],
            ContentProperties =
            [
                Property("Meta title", "shotsMetaTitle", shareTab, 1, text, composition: true),
                Property("Meta description", "shotsMetaDescription", shareTab, 2, new TextAreaProperty(), composition: true)
            ]
        });
        var clashTab = new Tab { Name = "Header", SortOrder = 40, IsCompositionTab = true };
        var clash = await SaveAsync(new ContentType
        {
            Name = "Shots page header", Alias = "shotsPageHeader", Icon = "title", IsComposition = true,
            Tabs = [clashTab, .. new ContentType().Tabs],
            ContentProperties = [Property("Heading", "shotsHeading", clashTab, 1, text, composition: true)]
        });
        var articleTab = new Tab { Name = "Content", SortOrder = 1 };
        var downloads = new Tab { Name = "Downloads", SortOrder = 5 };
        var article = await SaveAsync(new ContentType
        {
            Name = "Shots article", Alias = "shotsArticle", Icon = "article", CompositionIds = [share.Id],
            Tabs = [articleTab, downloads, .. new ContentType().Tabs],
            ContentProperties =
            [
                Property("Page title", "shotsPageTitle", articleTab, 1, text),
                Property("Reading time", "shotsReadingTime", articleTab, 2, new NumericProperty())
            ]
        });
        var journalTab = new Tab { Name = "Content", SortOrder = 1 };
        var journal = await SaveAsync(new ContentType
        {
            Name = "Shots journal", Alias = "shotsJournal", Icon = "newspaper", EnableListView = true,
            Description = "The journal landing page. Lists its articles.", CompositionIds = [share.Id],
            AllowedChildContentTypes = [article.Id], Tabs = [journalTab, .. new ContentType().Tabs],
            ContentProperties = [Property("Heading", "shotsHeading", journalTab, 1, text)]
        });
        var quote = await SaveAsync(new ContentType
        {
            Name = "Shots quote", Alias = "shotsQuote", Icon = "format_quote", IsElementType = true, CompositionIds = [share.Id]
        });
        var faqTab = new Tab { Name = "Content", SortOrder = 1 };
        var faq = await SaveAsync(new ContentType
        {
            Name = "Shots FAQ item", Alias = "shotsFaqItem", Icon = "help", IsElementType = true,
            BlockLabel = "{{shotsQuestion}}", Tabs = [faqTab, .. new ContentType().Tabs],
            ContentProperties = [Property("Question", "shotsQuestion", faqTab, 1, text)]
        });
        var pages = await SaveAsync(new ContentType { Name = "Shots pages", Alias = "shotsPages", IsFolder = true, Icon = "folder" });

        await site.Data.AllowUnderLegalAsync(journal.Id);
        await site.Data.AllowUnderLegalAsync(article.Id);
        var ids = new List<Guid>();
        foreach (var (type, name) in new[] { (journal, "Shots journal page"), (article, "Shots article one"), (article, "Shots article two") })
        {
            ids.Add(await site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<IContentService>().SaveContentAsync(
                new SaveContentParameters
                {
                    Content = new ContentItem
                    {
                        Name = name, ContentTypeId = type.Id, ContentTypeAlias = type.Alias, ParentId = site.Data.LegalId,
                        Published = true
                    }
                })).Entity!.Id));
        }

        return new Data(share, clash, journal, article, quote, faq, pages, ids);
    }

    private static PropertyType Property(string name, string alias, Tab tab, int sortOrder, IContentProperty editor,
        bool composition = false) => new()
    {
        Name = name, Alias = alias, Component = editor.GetType().FullName, ComponentAlias = editor.Alias, TabId = tab.Id,
        TabAlias = tab.Alias, SortOrder = sortOrder, FullWidth = editor.FullWidth, IsFromComposition = composition
    };

    private Task<ContentType> SaveAsync(ContentType type) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var saved = await sp.GetRequiredService<IContentService>().SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = type });
            return saved.Success && saved.Entity != null
                ? saved.Entity
                : throw new InvalidOperationException($"Type {type.Name}: {string.Join("; ", saved.Messages.Select(m => m.Message))}");
        });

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
}
