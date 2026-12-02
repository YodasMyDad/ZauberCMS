using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;

namespace ZauberCMS.Admin.E2E.Media;

/// <summary>
/// The media folder view (UI redesign R6.1; guide §7.8; RV-41; mock-ups screens-05-12/s07-a grid, s07-b table, s07-h
/// states, s10-a empty): cards or the table, remembered for the user; a hundred at a time with Show more; Filter by name
/// and the orders; the inline error with Retry. Each test lists a folder of its own at the top level, made through the
/// services and deleted when it is done, so the class runs with the tests that change the sample's data.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class MediaFolderTests(AdminSite site)
{
    private static ILocator Cards(IPage page) => page.Locator(".zauber-media-grid > li > .zauber-mcard");

    private static ILocator Rows(IPage page) => page.Locator(".zauber-media-table tbody tr");

    private static async Task<IPage> OpenFolderAsync(IBrowserContext context, Guid folderId)
    {
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, $"/admin/media/folder/{folderId}");
        await page.Locator(".zauber-media-toolbar").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
        return page;
    }

    private static ILocator ViewButton(IPage page, string name) =>
        page.Locator(".zauber-media-views").GetByRole(AriaRole.Radio, new() { Name = name });

    [Fact]
    public async Task Toggle_grid_table_and_page()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Many {data.Tag}");
        for (var i = 0; i < 101; i++)
        {
            await data.FolderAsync($"Item {i:000}", folder.Id);
        }

        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await OpenFolderAsync(context, folder.Id);

        // The header band: the name as the h1, its place under it, no tab strip (s07-a)
        await Assertions.Expect(page.Locator(".zauber-ws-title h1")).ToHaveTextAsync($"Many {data.Tag}");
        await Assertions.Expect(page.Locator(".zauber-ws-meta")).ToHaveTextAsync($"Media folder · Many {data.Tag}");
        await Assertions.Expect(page.Locator(".zauber-ws .rz-tabview")).ToHaveCountAsync(0);

        // A hundred cards, a folder's saying "Folder", never a count; Show more for the rest
        await Assertions.Expect(Cards(page)).ToHaveCountAsync(100);
        await Assertions.Expect(Cards(page).First.Locator(".zauber-mcard-meta")).ToHaveTextAsync("Folder");
        var more = page.Locator(".zauber-media-more").GetByRole(AriaRole.Button);
        await Assertions.Expect(more).ToHaveAccessibleNameAsync("Show 1 more (1 not shown)");
        await more.ClickAsync();
        await Assertions.Expect(Cards(page)).ToHaveCountAsync(101);
        await Assertions.Expect(page.Locator(".zauber-media-more")).ToHaveCountAsync(0);
        // The focus goes to the first new card
        await page.WaitForFunctionAsync("() => document.activeElement === document.querySelectorAll('.zauber-media-grid > li > .zauber-mcard')[100]");

        // A change made elsewhere (an item added to the folder) loads the list again with every page shown, from the
        // first: the second page is kept and the new item is in it, nothing drawn twice
        await data.FolderAsync("Item 101", folder.Id);
        await Assertions.Expect(Cards(page)).ToHaveCountAsync(102);
        await Assertions.Expect(page.Locator(".zauber-media-more")).ToHaveCountAsync(0);

        // The table: the same items, and the choice is kept for the user in this browser
        await ViewButton(page, "Table").ClickAsync();
        await Assertions.Expect(Rows(page)).ToHaveCountAsync(102);
        await Assertions.Expect(Cards(page)).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(".zauber-media-table thead th")).ToHaveTextAsync(
            [new System.Text.RegularExpressions.Regex(@"^\s*Name"), new("^Type$"), new("^Size$"), new(@"^\s*Last updated")]);
        await Assertions.Expect(Rows(page).First.Locator("td").Nth(2)).ToHaveTextAsync("—");
        // The table has no order drop-down: its headings sort (Name and Last updated)
        await Assertions.Expect(page.Locator(".zauber-media-sort")).ToHaveCountAsync(0);

        await page.ReloadAsync();
        await page.Locator(".zauber-media-toolbar").WaitForAsync();
        await Assertions.Expect(Rows(page)).ToHaveCountAsync(100);
        await Assertions.Expect(ViewButton(page, "Table")).ToHaveAttributeAsync("aria-checked", "true");

        await ViewButton(page, "Grid").ClickAsync();
        await Assertions.Expect(Cards(page)).ToHaveCountAsync(100);
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task Filter_by_name_and_sort_by_date()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Sorted {data.Tag}");
        var alpha = await data.ImageAsync("alpha.png", folder.Id);
        var beta = await data.ImageAsync("beta.png", folder.Id);
        var gamma = await data.PdfAsync("gamma.pdf", folder.Id);
        await data.DatedAsync(alpha.Id, new DateTime(2026, 10, 1, 9, 0, 0, DateTimeKind.Utc));
        await data.DatedAsync(beta.Id, new DateTime(2026, 10, 2, 9, 0, 0, DateTimeKind.Utc));
        await data.DatedAsync(gamma.Id, new DateTime(2026, 10, 3, 9, 0, 0, DateTimeKind.Utc));

        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await OpenFolderAsync(context, folder.Id);
        var names = Cards(page).Locator(".zauber-mcard-name");

        // Last updated, newest first by default (as Umbraco's media collection; a release note)
        await Assertions.Expect(page.Locator(".zauber-media-sort .rz-dropdown-label")).ToHaveTextAsync("Last updated, newest first");
        await Assertions.Expect(names).ToHaveTextAsync(["gamma.pdf", "beta.png", "alpha.png"]);
        // A file's card says its type and size; a PDF's picture its type
        await Assertions.Expect(Cards(page).First.Locator(".zauber-mcard-meta")).ToContainTextAsync("PDF · ");
        await Assertions.Expect(Cards(page).First.Locator(".zauber-mcard-badge")).ToHaveTextAsync("PDF");

        // The filter: any case, once the typing pauses
        var filter = page.GetByRole(AriaRole.Textbox, new() { Name = $"Filter Sorted {data.Tag} by name" });
        await filter.FillAsync("ALP");
        await Assertions.Expect(names).ToHaveTextAsync(["alpha.png"]);
        await filter.FillAsync("nothing like it");
        await Assertions.Expect(page.Locator(".zauber-empty h2")).ToHaveTextAsync($"Nothing in Sorted {data.Tag} matches “nothing like it”");
        await page.GetByRole(AriaRole.Button, new() { Name = "Clear filter" }).ClickAsync();
        await Assertions.Expect(names).ToHaveTextAsync(["gamma.pdf", "beta.png", "alpha.png"]);

        // The seven orders; oldest first
        await page.Locator(".zauber-media-sort").ClickAsync();
        var options = page.Locator(".rz-dropdown-panel [role=option]");
        await Assertions.Expect(options).ToHaveTextAsync(["Last updated, newest first", "Last updated, oldest first",
            "Date created, newest first", "Date created, oldest first", "Name, A to Z", "Name, Z to A", "Tree order"]);
        await options.Filter(new() { HasText = "Last updated, oldest first" }).ClickAsync();
        await Assertions.Expect(names).ToHaveTextAsync(["alpha.png", "beta.png", "gamma.pdf"]);

        // In the table, the Name heading sorts A to Z, and again Z to A; the sort is the grid's too
        await ViewButton(page, "Table").ClickAsync();
        var nameHeading = page.Locator(".zauber-media-table th").First;
        await nameHeading.GetByRole(AriaRole.Button).ClickAsync();
        await Assertions.Expect(nameHeading).ToHaveAttributeAsync("aria-sort", "ascending");
        await Assertions.Expect(Rows(page).Locator(".zauber-media-row-name")).ToHaveTextAsync(["alpha.png", "beta.png", "gamma.pdf"]);
        await nameHeading.GetByRole(AriaRole.Button).ClickAsync();
        await Assertions.Expect(nameHeading).ToHaveAttributeAsync("aria-sort", "descending");
        await Assertions.Expect(Rows(page).Locator(".zauber-media-row-name")).ToHaveTextAsync(["gamma.pdf", "beta.png", "alpha.png"]);
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task Load_failure_shows_retry()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Failing {data.Tag}");
        await data.ImageAsync("kept.png", folder.Id);

        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        IPage page;
        using (FailableMediaService.FailFolder(folder.Id))
        {
            page = await OpenFolderAsync(context, folder.Id);
            // In place of the cards: the region's error, the log line and Retry (s07-h, R3.3); the toolbar stays
            var error = page.Locator(".zauber-load-region .zauber-alert");
            await Assertions.Expect(error.Locator(".zauber-alert-title")).ToHaveTextAsync($"The media in Failing {data.Tag} could not be loaded");
            await Assertions.Expect(page.Locator(".zauber-media-toolbar")).ToBeVisibleAsync();
            await Assertions.Expect(Cards(page)).ToHaveCountAsync(0);
        }

        // Retry loads again: the card shows
        await page.Locator(".zauber-load-region").GetByRole(AriaRole.Button, new() { Name = "Retry" }).ClickAsync();
        await Assertions.Expect(Cards(page).Locator(".zauber-mcard-name")).ToHaveTextAsync(["kept.png"]);
    }
}
