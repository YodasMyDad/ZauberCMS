using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Membership.Parameters;

namespace ZauberCMS.Admin.E2E.Users;

/// <summary>
/// Roadmap R7.6 (guide §7.10; mock-ups <c>screens-05-12/s09-b</c>, <c>admin/p10-a</c>…<c>p10-d</c>; RV-42): a role's
/// users list on the shared list pattern. The role's name as the title with "Role · {n} users", Edit role, then the
/// role's Actions; one filter over username and email; the users newest updated first, 50 a page with the pager on the
/// server (the 200 cap is gone); at 768px and below the stacked list with "Show 50 more". The tests make users and
/// roles of their own, change them and delete them when done, so they run alone (TreeDataChangesCollection).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public partial class UsersTests(AdminSite site)
{
    [Fact]
    public async Task List_shows_role_members()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, $"/admin/users/list/{site.Data.EditorRoleId}");
        await AdminPage.WaitForLoadedAsync(page);

        // The band: the role's icon, its name as the h1 and how many users have it (other tests add editors as they run)
        await Assertions.Expect(page.Locator(".zauber-ws-head h1")).ToHaveTextAsync("Editor");
        await Assertions.Expect(page.Locator(".zauber-ws-title > .meta")).ToHaveTextAsync(new System.Text.RegularExpressions.Regex(@"^Role · \d+ users$"));
        await Assertions.Expect(page.Locator(".zauber-ws-head .zauber-ws-icon .rzi")).ToHaveTextAsync("edit_note");

        // One filter box, no column filters or sorting; Username, Email and Last updated
        var filter = page.Locator("input[data-zauber-users-filter]");
        await Assertions.Expect(filter).ToHaveAttributeAsync("placeholder", "Filter by username or email");
        await Assertions.Expect(filter).ToHaveAttributeAsync("aria-label", "Filter users");
        await Assertions.Expect(page.Locator(".zauber-users-table thead th")).ToHaveTextAsync(["Username", "Email", "Last updated"]);
        await Assertions.Expect(page.Locator(".zauber-users-table thead button")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(".rz-data-grid")).ToHaveCountAsync(0);

        // Erin and Eddie, each a link to their page named by the name alone (the initials are hidden from it)
        var erin = page.Locator(".zauber-users-table tbody tr").Filter(new LocatorFilterOptions { HasText = "Erin Editor" });
        await Assertions.Expect(erin.Locator("td").Nth(1)).ToHaveTextAsync("erin@example.test");
        await Assertions.Expect(erin.Locator(".zauber-avatar")).ToHaveTextAsync("EE");
        await Assertions.Expect(erin.Locator(".zauber-avatar")).ToHaveAttributeAsync("aria-hidden", "true");
        await Assertions.Expect(erin.GetByRole(AriaRole.Link, new() { Name = "Erin Editor", Exact = true })).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator(".zauber-users-table tbody tr").Filter(new LocatorFilterOptions { HasText = "Eddie Editor" }))
            .ToHaveCountAsync(1);
        // No member is listed under Editor
        await Assertions.Expect(page.Locator(".zauber-users-table tbody tr").Filter(new LocatorFilterOptions { HasText = "Max Member" }))
            .ToHaveCountAsync(0);

        // Newest updated first: the dates read in "Last updated" order (RV-42); the sample's users were saved today
        await Assertions.Expect(erin.Locator("td").Nth(2)).ToHaveTextAsync(new System.Text.RegularExpressions.Regex("^(Now|.+ ago)$"));

        Assert.Empty(await AxeReport.RunAsync(page));

        // The role's Actions: Delete, in red after the title row (the Users tree's items for the role)
        Assert.Equal(["Delete"], await OpenActionsAsync(page));
        await CloseActionsAsync(page);

        // Edit role opens the role's page
        await page.Locator(".zauber-ws-actions").GetByRole(AriaRole.Button, new() { Name = "Edit role", Exact = true }).ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => url.EndsWith($"/admin/users/editrole/{site.Data.EditorRoleId}", StringComparison.OrdinalIgnoreCase));

        // A user's link opens their page
        await page.GoBackAsync();
        await page.Locator(".zauber-users-table").GetByRole(AriaRole.Link, new() { Name = "Erin Editor", Exact = true }).ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => url.EndsWith($"/admin/users/edit/{site.Data.EditorUserId}", StringComparison.OrdinalIgnoreCase));

        // The Admin role has no Actions (no item is for it)
        await AdminPage.GotoAsync(page, $"/admin/users/list/{site.Data.AdminRoleId}");
        await Assertions.Expect(page.Locator(".zauber-ws-head h1")).ToHaveTextAsync("Admin");
        await Assertions.Expect(page.Locator(".zauber-ws-actions [data-zauber-actions]")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(".zauber-ws-actions").GetByRole(AriaRole.Button, new() { Name = "Edit role" })).ToHaveCountAsync(1);

        // A role that isn't there says so in place, with the way to Users
        await AdminPage.GotoAsync(page, $"/admin/users/list/{Guid.NewGuid()}");
        await Assertions.Expect(page.Locator(".zauber-page-state h1")).ToHaveTextAsync("Role not found");
        await Assertions.Expect(page.GetByRole(AriaRole.Link, new() { Name = "Go to Users" })).ToHaveCountAsync(1);
        await AdminPage.AssertNoErrorAsync(page);
    }

    /// <summary>Opens the page's Actions (its header's) and returns its items as they read.</summary>
    internal static async Task<List<string>> OpenActionsAsync(IPage page)
    {
        await page.Locator(".zauber-ws-actions [data-zauber-actions]").ClickAsync();
        var items = page.Locator(".rz-context-menu [role=menuitem] .rz-navigation-item-text");
        await items.First.WaitForAsync();
        return (await items.AllTextContentsAsync()).Select(t => t.Trim()).ToList();
    }

    /// <summary>Closes the open Actions menu with Escape.</summary>
    internal static async Task CloseActionsAsync(IPage page)
    {
        // Wait for Radzen's focus script to enter the context menu before sending Escape (matching UsersKeyboardTests, ZA-1569).
        await page.WaitForFunctionAsync("() => !!document.activeElement?.closest('.rz-context-menu')");
        await page.Keyboard.PressAsync("Escape");
        await page.Locator(".rz-context-menu").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
    }

    /// <summary>A users list row's name, without the initials before it.</summary>
    internal static ILocator RowName(ILocator row) => row.Locator(".zauber-list-name > span").Last;

    private const int Count = 205;

    [Fact]
    public async Task List_pages_past_200_and_filters()
    {
        var role = await CreateRoleWithUsersAsync();
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/users/list/{role.Id}");
            await AdminPage.WaitForLoadedAsync(page);

            var rows = page.Locator(".zauber-users-table tbody tr");
            var range = page.Locator(".zauber-list-pager > span").First;
            await Assertions.Expect(page.Locator(".zauber-ws-title > .meta")).ToHaveTextAsync($"Role · {Count} users");
            await Assertions.Expect(rows).ToHaveCountAsync(50);
            await Assertions.Expect(range).ToHaveTextAsync($"1–50 of {Count}");
            // Newest updated first: the last one made heads the list
            await Assertions.Expect(RowName(rows.First)).ToHaveTextAsync(Name(Count));

            // The fifth page, past the old cap of 200: the five made first
            await page.Locator(".zauber-list-pager").GetByRole(AriaRole.Button, new() { Name = "Page 5", Exact = true }).ClickAsync();
            await Assertions.Expect(range).ToHaveTextAsync($"201–{Count} of {Count}");
            await Assertions.Expect(rows).ToHaveCountAsync(Count - 200);
            await Assertions.Expect(RowName(rows.Last)).ToHaveTextAsync(Name(1));
            await Assertions.Expect(page.Locator(".zauber-list-page[aria-current=page]")).ToHaveTextAsync("5");

            // By email (no username holds "paging"), then by username; the count stays the role's
            var filter = page.Locator("input[data-zauber-users-filter]");
            await filter.FillAsync("pager-007@paging");
            await Assertions.Expect(rows).ToHaveCountAsync(1);
            await Assertions.Expect(RowName(rows.First)).ToHaveTextAsync(Name(7));
            await filter.FillAsync("Pager 20");
            await Assertions.Expect(rows).ToHaveCountAsync(6);
            await Assertions.Expect(page.Locator(".zauber-list-pager")).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".zauber-ws-title > .meta")).ToHaveTextAsync($"Role · {Count} users");

            // No matches: said with the filter's text, and Clear filter brings the list back
            await filter.FillAsync("gabriel");
            var empty = page.Locator(".zauber-empty");
            await Assertions.Expect(empty.Locator("h2")).ToHaveTextAsync("No users match “gabriel”");
            await Assertions.Expect(empty.Locator(".zauber-empty-text"))
                .ToHaveTextAsync("Filtering looks at usernames and email addresses. Try fewer letters.");
            Assert.Empty(await AxeReport.RunAsync(page));
            await empty.GetByRole(AriaRole.Button, new() { Name = "Clear filter" }).ClickAsync();
            await Assertions.Expect(rows).ToHaveCountAsync(50);
            await Assertions.Expect(filter).ToHaveValueAsync("");

            // At 390 the stacked list, and "Show 50 more" adds the next page under it
            await page.SetViewportSizeAsync(390, 844);
            var stacked = page.Locator(".zauber-list-stack > li");
            await Assertions.Expect(stacked).ToHaveCountAsync(50);
            await Assertions.Expect(stacked.First.Locator(".zauber-list-meta"))
                .ToHaveTextAsync(new System.Text.RegularExpressions.Regex($"^{Email(Count)} · "));
            var more = page.Locator(".zauber-list-more button");
            await Assertions.Expect(more.Locator(".rz-button-text")).ToHaveTextAsync($"Show 50 more ({Count - 50} not shown)");
            await more.ClickAsync();
            await Assertions.Expect(stacked).ToHaveCountAsync(100);
            Assert.Empty(await AxeReport.RunAsync(page));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteRoleWithUsersAsync(role);
        }
    }

    private static string Name(int i) => $"Pager {i:000}";

    private static string Email(int i) => $"pager-{i:000}@paging.test";

    // The role and its users, made through Identity's own managers (no passwords: nobody signs in as them), one at a
    // time, so each is updated after the one before
    private Task<Role> CreateRoleWithUsersAsync() => site.Data.AsAdministratorAsync(async sp =>
    {
        var saved = await sp.GetRequiredService<IMembershipService>().SaveRoleAsync(new SaveRoleParameters
        {
            Role = new Role { Name = "Paging test", Icon = "badge" }
        });
        Assert.True(saved.Success, "The test's role was not made");
        var users = sp.GetRequiredService<UserManager<User>>();
        for (var i = 1; i <= Count; i++)
        {
            var user = new User { UserName = Name(i), Email = Email(i), EmailConfirmed = true };
            Assert.True((await users.CreateAsync(user)).Succeeded, $"{Name(i)} was not made");
            Assert.True((await users.AddToRoleAsync(user, "Paging test")).Succeeded, $"{Name(i)} was not given the role");
        }

        return saved.Entity!;
    });

    private Task DeleteRoleWithUsersAsync(Role role) => site.Data.AsAdministratorAsync(async sp =>
    {
        var membership = sp.GetRequiredService<IMembershipService>();
        var users = await membership.QueryUsersAsync(new QueryUsersParameters { Roles = ["Paging test"], AmountPerPage = 1000 });
        foreach (var user in users.Items)
        {
            await membership.DeleteUserAsync(new DeleteUserParameters { Id = user.Id });
        }

        Assert.True((await membership.DeleteRoleAsync(new DeleteRoleParameters { Id = role.Id })).Success, "The test's role was not deleted");
        return true;
    });
}
