using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Shared.Models;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// The content picker's panel (R3.19; guide §7.6; mock-ups editors/e04-b, e04-d): a search replaces the tree with its
/// results, pages are chosen up to the editor's maximum and come back as cards in the order chosen, and pages of a type
/// the property doesn't allow are greyed out and can't be chosen. The test makes its own types and pages (under Legal)
/// and removes them when it is done; it adds pages, so it runs with the tests that do (TreeDataChangesCollection).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class ContentPickerTests
{
    private readonly AdminSite site;

    public ContentPickerTests(AdminSite site) => this.site = site;

    [Fact]
    public async Task Search_and_choose_two_adds_both()
    {
        var made = new Made();
        var done = false;
        IBrowserContext? context = null;
        try
        {
            await MakeAsync(made, new ContentPickerSettings { MaxAllowed = 3 });
            var one = await PageAsync(made, $"{made.Tag} zebra one");
            var two = await PageAsync(made, $"{made.Tag} zebra two");
            context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, made);

            // Add content opens the panel, named for the property and its maximum
            var related = Picker(page);
            await related.GetByRole(AriaRole.Button, new() { Name = "Add content" }).ClickAsync();
            var panel = page.Locator("[data-zauber-panel]");
            await Assertions.Expect(panel.Locator(".bm-title")).ToHaveTextAsync("Choose content");
            await Assertions.Expect(panel.Locator(".zauber-panel-subtitle")).ToHaveTextAsync("For Related · up to 3");
            var count = panel.Locator(".zauber-picker-count");
            await Assertions.Expect(count).ToHaveTextAsync("0 of 3 chosen");
            await Assertions.Expect(panel.Locator(".zauber-picker-tree")).ToHaveCountAsync(1);

            // A search replaces the tree with its results, and the status says how many match
            await panel.GetByRole(AriaRole.Searchbox, new() { Name = "Search content" }).FillAsync($"{made.Tag} zebra");
            var results = panel.Locator(".zauber-picker-results button.zauber-picker-result");
            await Assertions.Expect(results).ToHaveCountAsync(2);
            await Assertions.Expect(panel.Locator(".zauber-picker-tree")).ToHaveCountAsync(0);
            await Assertions.Expect(panel.Locator(".zauber-picker-status")).ToHaveTextAsync("2 items match.");

            // Both chosen, the second one first: each pressed, the footer counts them
            var resultTwo = results.Filter(new() { HasText = two.Name! });
            var resultOne = results.Filter(new() { HasText = one.Name! });
            await Assertions.Expect(resultTwo).ToHaveAttributeAsync("aria-pressed", "false");
            await resultTwo.ClickAsync();
            await Assertions.Expect(resultTwo).ToHaveAttributeAsync("aria-pressed", "true");
            await Assertions.Expect(count).ToHaveTextAsync("1 of 3 chosen");
            await resultOne.ClickAsync();
            await Assertions.Expect(resultOne).ToHaveAttributeAsync("aria-pressed", "true");
            await Assertions.Expect(count).ToHaveTextAsync("2 of 3 chosen");

            // Choose closes the panel: both are cards, in the order chosen
            await ChooseAsync(page);
            await Assertions.Expect(related.Locator(".zauber-picked-name")).ToHaveTextAsync([two.Name!, one.Name!]);

            // Saved: both ids, in that order
            await SaveAsync(page, made);
            Assert.Equal([two.Id, one.Id], (await StoredPicksAsync(made)).ToPickerIds());
            await AdminPage.AssertNoErrorAsync(page);

            await DeletePageWhileOpenAsync(page, made);
            done = true;
        }
        finally
        {
            var left = await RemoveAsync(made);
            if (context != null)
            {
                await context.DisposeAsync();
            }

            Assert.True(!done || left.Count == 0, "The test's data was not all removed: " + string.Join("; ", left));
        }
    }

    [Fact]
    public async Task Disallowed_types_are_greyed_out()
    {
        var made = new Made();
        var done = false;
        IBrowserContext? context = null;
        try
        {
            // A type of its own is the one the picker allows; a page of the sample site's Content page type is not
            var allowed = await TypeAsync(made, new ContentType
            {
                Name = $"Allowed {made.Tag}", Alias = $"allowed{made.Tag}", Icon = "verified", Tabs = new ContentType().Tabs
            });
            await MakeAsync(made, new ContentPickerSettings { MaxAllowed = 2, AllowedContentTypes = [allowed.Id] });
            var allowedPage = await PageAsync(made, $"{made.Tag} allowed page", allowed);
            var otherPage = await PageAsync(made, $"{made.Tag} other page");
            context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, made);

            await Picker(page).GetByRole(AriaRole.Button, new() { Name = "Add content" }).ClickAsync();
            var panel = page.Locator("[data-zauber-panel]");
            var count = panel.Locator(".zauber-picker-count");
            await Assertions.Expect(count).ToHaveTextAsync("0 of 2 chosen");

            // Why some pages are greyed out: one line, above the tree
            var status = panel.Locator(".zauber-picker-status");
            await Assertions.Expect(status).ToHaveTextAsync("Greyed-out pages are of a type that can't be chosen here.");
            var tree = panel.Locator(".zauber-picker-tree");
            Assert.True((await status.BoundingBoxAsync())!.Y < (await tree.BoundingBoxAsync())!.Y, "The line is not above the tree");

            // The page of another type, under Legal: greyed out, its row aria-disabled (ContentTree.Selectable, as the
            // Move picker's places), said as such; a click chooses nothing
            await SidebarTree.ExpandAsync(page, PanelRow(page, site.Data.HomeId));
            await SidebarTree.ExpandAsync(page, PanelRow(page, site.Data.LegalId));
            var otherName = panel.Locator($"[data-zauber-tree-item=\"{otherPage.Id:D}\"]");
            await Assertions.Expect(otherName).ToHaveAttributeAsync("data-zauber-tree-off", "true");
            await Assertions.Expect(PanelRow(page, otherPage.Id)).ToHaveAttributeAsync("aria-disabled", "true");
            await Assertions.Expect(otherName.Locator(".rz-sr-only")).ToHaveTextAsync(", can't be chosen");
            // aria-disabled only: the row still takes a click (Playwright waits for an enabled one unless forced)
            await otherName.ClickAsync(new() { Force = true });
            await Assertions.Expect(count).ToHaveTextAsync("0 of 2 chosen");
            await Assertions.Expect(panel.Locator(".zauber-tree-chosen")).ToHaveCountAsync(0);

            // The page of the allowed type is not greyed out
            var allowedName = panel.Locator($"[data-zauber-tree-item=\"{allowedPage.Id:D}\"]");
            await Assertions.Expect(allowedName).Not.ToHaveAttributeAsync("data-zauber-tree-off", "true");
            await Assertions.Expect(PanelRow(page, allowedPage.Id)).Not.ToHaveAttributeAsync("aria-disabled", "true");

            // Searched: the other page's result is aria-disabled and a click chooses nothing; the allowed one is chosen
            await panel.GetByRole(AriaRole.Searchbox, new() { Name = "Search content" }).FillAsync(made.Tag);
            var results = panel.Locator(".zauber-picker-results button.zauber-picker-result");
            var otherResult = results.Filter(new() { HasText = otherPage.Name! });
            var allowedResult = results.Filter(new() { HasText = allowedPage.Name! });
            await Assertions.Expect(otherResult).ToHaveAttributeAsync("aria-disabled", "true");
            await Assertions.Expect(otherResult.Locator(".rz-sr-only")).ToHaveTextAsync(", can't be chosen");
            // aria-disabled only: the button still takes a click (Playwright waits for an enabled one unless forced)
            await otherResult.ClickAsync(new() { Force = true });
            await Assertions.Expect(otherResult).ToHaveAttributeAsync("aria-pressed", "false");
            await Assertions.Expect(count).ToHaveTextAsync("0 of 2 chosen");

            await Assertions.Expect(allowedResult).Not.ToHaveAttributeAsync("aria-disabled", "true");
            await allowedResult.ClickAsync();
            await Assertions.Expect(allowedResult).ToHaveAttributeAsync("aria-pressed", "true");
            await Assertions.Expect(count).ToHaveTextAsync("1 of 2 chosen");

            await ChooseAsync(page);
            await Assertions.Expect(Picker(page).Locator(".zauber-picked-name")).ToHaveTextAsync([allowedPage.Name!]);
            await SaveAsync(page, made);
            Assert.Equal([allowedPage.Id], (await StoredPicksAsync(made)).ToPickerIds());
            await AdminPage.AssertNoErrorAsync(page);

            await DeletePageWhileOpenAsync(page, made);
            done = true;
        }
        finally
        {
            var left = await RemoveAsync(made);
            if (context != null)
            {
                await context.DisposeAsync();
            }

            Assert.True(!done || left.Count == 0, "The test's data was not all removed: " + string.Join("; ", left));
        }
    }

    // ZA-990: a picker of one whose choice came from the search: the tree that comes back when the search is cleared shows
    // that choice, not the pick the panel opened with, and the old pick clicked is the choice again
    [Fact]
    public async Task ZA990_a_picker_of_one_s_tree_follows_a_choice_from_the_search()
    {
        var made = new Made();
        var done = false;
        IBrowserContext? context = null;
        try
        {
            await MakeAsync(made, new ContentPickerSettings { MaxAllowed = 1 });
            var first = await PageAsync(made, $"{made.Tag} first");
            var second = await PageAsync(made, $"{made.Tag} second");
            context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, made);
            var panel = page.Locator("[data-zauber-panel]");

            // The first page chosen in the tree
            await Picker(page).GetByRole(AriaRole.Button, new() { Name = "Add content" }).ClickAsync();
            await ExpandToLegalAsync(page);
            await PanelName(page, first.Id).ClickAsync();
            await Assertions.Expect(PanelRow(page, first.Id)).ToHaveAttributeAsync("aria-selected", "true");
            await ChooseAsync(page);
            await Assertions.Expect(Picker(page).Locator(".zauber-picked-name")).ToHaveTextAsync([first.Name!]);

            // Replace content opens the panel on it; the second is chosen from the search
            await Picker(page).GetByRole(AriaRole.Button, new() { Name = "Replace content" }).ClickAsync();
            await ExpandToLegalAsync(page);
            await Assertions.Expect(PanelRow(page, first.Id)).ToHaveAttributeAsync("aria-selected", "true");
            var search = panel.GetByRole(AriaRole.Searchbox, new() { Name = "Search content" });
            await search.FillAsync($"{made.Tag} second");
            var result = panel.Locator(".zauber-picker-results button.zauber-picker-result").Filter(new() { HasText = second.Name! });
            await result.ClickAsync();
            await Assertions.Expect(result).ToHaveAttributeAsync("aria-pressed", "true");

            // The search cleared: the tree shows the second as the choice, and the first no longer
            await search.FillAsync(string.Empty);
            await Assertions.Expect(panel.Locator(".zauber-picker-tree")).ToHaveCountAsync(1);
            await ExpandToLegalAsync(page);
            await Assertions.Expect(PanelRow(page, second.Id)).ToHaveAttributeAsync("aria-selected", "true");
            await Assertions.Expect(PanelRow(page, first.Id)).Not.ToHaveAttributeAsync("aria-selected", "true");

            // The first clicked again is the choice, and Choose keeps it
            await PanelName(page, first.Id).ClickAsync();
            await Assertions.Expect(PanelRow(page, first.Id)).ToHaveAttributeAsync("aria-selected", "true");
            await Assertions.Expect(PanelRow(page, second.Id)).Not.ToHaveAttributeAsync("aria-selected", "true");
            await ChooseAsync(page);
            await Assertions.Expect(Picker(page).Locator(".zauber-picked-name")).ToHaveTextAsync([first.Name!]);
            await SaveAsync(page, made);
            Assert.Equal([first.Id], (await StoredPicksAsync(made)).ToPickerIds());
            await AdminPage.AssertNoErrorAsync(page);

            await DeletePageWhileOpenAsync(page, made);
            done = true;
        }
        finally
        {
            var left = await RemoveAsync(made);
            if (context != null)
            {
                await context.DisposeAsync();
            }

            Assert.True(!done || left.Count == 0, "The test's data was not all removed: " + string.Join("; ", left));
        }
    }

    // The panel's tree opened down to Legal, where the test's pages are
    private async Task ExpandToLegalAsync(IPage page)
    {
        await SidebarTree.ExpandAsync(page, PanelRow(page, site.Data.HomeId));
        await SidebarTree.ExpandAsync(page, PanelRow(page, site.Data.LegalId));
    }

    // A page's name in the side panel's tree: a click on it chooses the page
    private static ILocator PanelName(IPage page, Guid itemId) =>
        page.Locator($"[data-zauber-panel] [data-zauber-tree-item=\"{itemId:D}\"]");

    // The picker's editor: one group named by the property
    private static ILocator Picker(IPage page) => page.Locator("[role=group][aria-label=\"Related\"]").First;

    // A node's row in the side panel's tree, by the id its template marks its name with
    private static ILocator PanelRow(IPage page, Guid itemId) =>
        page.Locator("[data-zauber-panel] .rz-treenode-content")
            .Filter(new LocatorFilterOptions { Has = page.Locator($"[data-zauber-tree-item=\"{itemId:D}\"]") });

    private static async Task OpenAsync(IPage page, Made made)
    {
        await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{made.PageId}");
        await page.Locator("input.zauber-name-field").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
    }

    private static async Task ChooseAsync(IPage page)
    {
        var panel = page.Locator("[data-zauber-panel]");
        await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Choose" }).ClickAsync();
        await Assertions.Expect(panel).ToHaveCountAsync(0);
    }

    // Saved from the footer, once the toast says so
    private static async Task SaveAsync(IPage page, Made made)
    {
        await page.Locator(".zauber-footer-actions").Last.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast.ok .zauber-toast-title"))
            .ToHaveTextAsync($"'Picker {made.Tag}' saved");
    }

    // The picker's value as saved: the draft's when the page has one
    private async Task<string> StoredPicksAsync(Made made)
    {
        var stored = await site.Data.GetPageAsync(made.PageId!.Value) ?? throw new InvalidOperationException("The page is gone.");
        var saved = stored.UnpublishedContent?.JsonContent ?? stored;
        return saved.PropertyData.Single(p => p.Alias == "related").Value;
    }

    // Deleted while the page is open, so its editor leaves it on a live circuit (ZA-782)
    private async Task DeletePageWhileOpenAsync(IPage page, Made made)
    {
        var pageId = made.PageId!.Value;
        await site.Data.DeletePageAsync(pageId);
        made.PageId = null;
        await AdminPage.WaitForUrlAsync(page, url => !url.Contains(pageId.ToString(), StringComparison.OrdinalIgnoreCase));
    }

    // ---- The test's own data: a type with a content picker and a page of it under Legal, the pages it picks (under
    //      Legal too) and any other type ----

    private sealed class Made
    {
        public string Tag { get; } = Guid.NewGuid().ToString("N")[..8];
        public List<Guid> TypeIds { get; } = [];
        public Guid? PageId { get; set; }
        public List<Guid> OtherPageIds { get; } = [];
    }

    // The picker's type, "Related" its one property, and a page of it (never published) under Legal
    private async Task MakeAsync(Made made, ContentPickerSettings settings)
    {
        var tab = new Tab { Name = "Content", SortOrder = 1 };
        var tabs = new ContentType().Tabs;
        tabs.Insert(0, tab);
        var editor = new ContentPickerProperty();
        var type = await TypeAsync(made, new ContentType
        {
            Name = $"Picker {made.Tag}", Alias = $"picker{made.Tag}", Icon = "account_tree", Tabs = tabs,
            ContentProperties =
            [
                new PropertyType
                {
                    Name = "Related", Alias = "related", Component = editor.GetType().FullName,
                    ComponentAlias = editor.Alias, TabId = tab.Id, TabAlias = tab.Alias, SortOrder = 1,
                    Settings = JsonSerializer.Serialize(settings)
                }
            ]
        });

        var content = new ContentItem
        {
            Name = $"Picker {made.Tag}", ContentTypeId = type.Id, ContentTypeAlias = type.Alias,
            ParentId = site.Data.LegalId, Published = false
        };
        made.PageId = (await SaveAsync(content)).Id;
    }

    private async Task<ContentType> TypeAsync(Made made, ContentType type)
    {
        var saved = await site.Data.AsAdministratorAsync(async sp => Ok(await sp.GetRequiredService<IContentService>()
            .SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = type },
                TestContext.Current.CancellationToken), $"Type {type.Name}"));
        made.TypeIds.Add(saved.Id);
        await site.Data.AllowUnderLegalAsync(saved.Id);
        return saved;
    }

    // A page to pick, under Legal: of the sample site's Content page type, or of the type given
    private async Task<ContentItem> PageAsync(Made made, string name, ContentType? type = null)
    {
        var page = type == null
            ? await site.Data.CreatePageAsync(name, site.Data.LegalId)
            : await SaveAsync(new ContentItem
            {
                Name = name, ContentTypeId = type.Id, ContentTypeAlias = type.Alias, ParentId = site.Data.LegalId,
                Published = true
            });
        made.OtherPageIds.Add(page.Id);
        return page;
    }

    private Task<ContentItem> SaveAsync(ContentItem content) =>
        site.Data.AsAdministratorAsync(async sp => Ok(await sp.GetRequiredService<IContentService>()
            .SaveContentAsync(new SaveContentParameters { Content = content, Blocks = [] },
                TestContext.Current.CancellationToken), $"Page {content.Name}"));

    // Removes what was made: the pages, then the types (a type cannot go while it has a page)
    private Task<List<string>> RemoveAsync(Made made) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var left = new List<string>();
            var content = sp.GetRequiredService<IContentService>();
            foreach (var pageId in new[] { made.PageId }.OfType<Guid>().Concat(made.OtherPageIds))
            {
                if (!(await content.DeleteContentAsync(new DeleteContentParameters { ContentId = pageId, MoveToRecycleBin = false })).Success)
                {
                    left.Add($"the page {pageId}");
                }
            }

            foreach (var typeId in made.TypeIds)
            {
                if (!(await content.DeleteContentTypeAsync(new DeleteContentTypeParameters { ContentTypeId = typeId })).Success)
                {
                    left.Add($"the content type {typeId}");
                }
            }

            return left;
        });

    private static T Ok<T>(HandlerResult<T> result, string what) =>
        result.Success && result.Entity != null
            ? result.Entity
            : throw new InvalidOperationException($"{what}: {string.Join("; ", result.Messages.Select(m => m.Message))}");
}
