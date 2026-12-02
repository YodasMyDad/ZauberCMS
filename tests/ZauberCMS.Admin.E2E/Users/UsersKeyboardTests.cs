using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Keyboard;

namespace ZauberCMS.Admin.E2E.Users;

/// <summary>
/// The keyboard pass of the Users pages (guide §9, §14.2; R7.6–R7.8): Tab from the top of the users list, a user's page
/// and a role's page reaches the workspace with a visible focus at every stop and no trap; the user's Actions open from
/// the keyboard and Escape gives the focus back. Ctrl S on the user and role pages is WorkspaceKeysTests'.
/// </summary>
public class UsersKeyboardTests(AdminSite site)
{
    [Theory]
    [InlineData("list")]
    [InlineData("user")]
    [InlineData("role")]
    public async Task Every_stop_shows_its_focus_and_none_traps_it(string screen)
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, screen switch
        {
            "list" => $"/admin/users/list/{site.Data.EditorRoleId}",
            "user" => $"/admin/users/edit/{site.Data.EditorUserId}",
            _ => $"/admin/users/editrole/{site.Data.EditorRoleId}"
        });
        await AdminPage.WaitForLoadedAsync(page);

        var (stops, ended) = await KeyboardWalk.RunAsync(page);

        Assert.Contains(stops, s => s.Region == "workspace");
        Assert.DoesNotContain("trap", ended, StringComparison.Ordinal);
        var hidden = stops.Where(s => s.Indicator == false || s.Note.Contains("trap", StringComparison.Ordinal)).ToList();
        Assert.True(hidden.Count == 0, string.Join(Environment.NewLine,
            hidden.Select(s => $"{s.Index} {s.Region} {s.Element} '{s.Name}' indicator={s.Indicator} {s.Note}")));
    }

    [Fact]
    public async Task The_user_page_s_actions_open_by_keyboard_and_escape_returns_the_focus()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, $"/admin/users/edit/{site.Data.EditorUserId}");
        await AdminPage.WaitForLoadedAsync(page);

        var actions = page.Locator(".zauber-ws-actions [data-zauber-actions]");
        await actions.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await page.Locator(".rz-context-menu [role=menuitem]").First.WaitForAsync();
        await Assertions.Expect(actions).ToHaveAttributeAsync("aria-expanded", "true");
        await page.WaitForFunctionAsync("() => !!document.activeElement?.closest('.rz-context-menu')");
        await page.Keyboard.PressAsync("Escape");
        await page.Locator(".rz-context-menu").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
        await Assertions.Expect(actions).ToBeFocusedAsync();

        await AdminPage.AssertNoErrorAsync(page);
    }
}
