using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.RecycleBin;
using ZauberCMS.Admin.E2E.Trees;

namespace ZauberCMS.Admin.E2E.Settings;

/// <summary>
/// Roadmap R7.4 (guide §7.10 H05; mock-ups <c>admin/p07-a</c>, <c>p07-b</c>, <c>p21-a</c>, <c>p21-b</c>; RV-43): the
/// audit log on the list pattern. One toolbar filter (the description holds the text, any case, on the server), then
/// Description and Date, newest first, the date and time ("Today, 09:12"), 25 a page with the pager; a filter that
/// matches nothing says so with Clear filter; at 390 stacked rows, the filter and the same pager. The table is named
/// (ZA-685). The test saves a page of its own (under Legal) to have an entry to find, and deletes it, so it runs alone
/// (TreeDataChangesCollection).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class AuditLogTests(AdminSite site)
{
    private const string Path = "/admin/settings/auditlog";

    [Fact]
    public async Task Filter_by_text_shows_matching_save()
    {
        var item = await site.Data.CreatePageAsync("Islington Rooftop Extension", site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, Path);

            // The header band, the filter, then Description and Date (newest first), 25 a page with the pager
            await Assertions.Expect(page.Locator(".zauber-ws-head h1")).ToHaveTextAsync("Audit log");
            var table = page.Locator("table.zauber-audit-table");
            await Assertions.Expect(table).ToHaveAttributeAsync("aria-label", "Audit log");
            await Assertions.Expect(table.Locator("thead th")).ToHaveTextAsync([new Regex("^Description$"), new Regex("^Date")]);
            await Assertions.Expect(table.Locator("thead th").Nth(1)).ToHaveAttributeAsync("aria-sort", "descending");
            await Assertions.Expect(table.Locator("tbody tr")).ToHaveCountAsync(25);
            await Assertions.Expect(page.Locator(".zauber-list-pager")).ToContainTextAsync(new Regex("^1–25 of [\\d,]+"));
            // The newest entry is the test's page's save, today, with its time
            await Assertions.Expect(table.Locator("tbody tr").First.Locator("td").Nth(1)).ToHaveTextAsync(new Regex("^Today, \\d\\d:\\d\\d$"));
            await RecycleBinPageTests.AssertNoAxeViolationsAsync(page);

            // Filtered by a word of the description, in another case: only its entries
            var filter = page.GetByRole(AriaRole.Textbox, new PageGetByRoleOptions { Name = "Filter the audit log" });
            await Assertions.Expect(filter).ToHaveAttributeAsync("placeholder", "Filter by description");
            await filter.FillAsync("islington rooftop");
            await Assertions.Expect(table.Locator("tbody tr")).Not.ToHaveCountAsync(25);
            var descriptions = await table.Locator("tbody tr td:first-child").AllInnerTextsAsync();
            Assert.NotEmpty(descriptions);
            Assert.All(descriptions, d => Assert.Contains("Islington Rooftop Extension", d));
            await Assertions.Expect(page.Locator(".zauber-list-pager")).ToHaveCountAsync(0);

            // Nothing matches: says so, with Clear filter, no pager (p21-b)
            await filter.FillAsync("no entry has this");
            await Assertions.Expect(page.Locator(".zauber-empty")).ToContainTextAsync("No entries match “no entry has this”");
            await Assertions.Expect(page.Locator(".zauber-empty")).ToContainTextAsync("The filter looks for this text in each description.");
            await RecycleBinPageTests.AssertNoAxeViolationsAsync(page);
            await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Clear filter" }).ClickAsync();
            await Assertions.Expect(table.Locator("tbody tr")).ToHaveCountAsync(25);
            await Assertions.Expect(filter).ToHaveValueAsync(string.Empty);

            // The next page, then oldest first
            await page.Locator(".zauber-list-pager").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Next page" }).ClickAsync();
            await Assertions.Expect(page.Locator(".zauber-list-pager")).ToContainTextAsync(new Regex("^26–"));
            await table.Locator("thead th").Nth(1).Locator("button").ClickAsync();
            await Assertions.Expect(table.Locator("thead th").Nth(1)).ToHaveAttributeAsync("aria-sort", "ascending");
            await Assertions.Expect(page.Locator(".zauber-list-pager")).ToContainTextAsync(new Regex("^1–25 of"));

            // At 390: the filter, stacked rows with their dates, the same pager (p07-b)
            await page.SetViewportSizeAsync(390, 844);
            await Assertions.Expect(filter).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator("ul.zauber-audit-stack li")).ToHaveCountAsync(25);
            await Assertions.Expect(page.Locator(".zauber-list-pager")).ToBeVisibleAsync();
            await RecycleBinPageTests.AssertNoAxeViolationsAsync(page);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(item.Id);
        }
    }
}
