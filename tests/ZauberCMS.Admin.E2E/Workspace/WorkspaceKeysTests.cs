using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Data.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Membership.Parameters;
using SettingsModel = ZauberCMS.Core.Settings.GlobalSettings;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// Ctrl S in the workspaces outside Content (R3.7; UI-UX guide §7.3, §9): the page footer's Save (AdminFooterActions)
/// in the user, role and content type editors (the EditForm's submit) and in Global settings (a Save callback). A value
/// typed and not left yet is saved, and each footer shows "Ctrl S to save" with its Save's aria-keyshortcuts. It changes
/// a user, a role and a content type of its own and the site's name, and puts them back, so it runs with the tests that
/// change shared data (TreeDataChangesCollection).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class WorkspaceKeysTests(AdminSite site)
{
    // The page's footer: the one with the Save that Ctrl S presses
    private static ILocator Footer(IPage page) =>
        page.Locator(".zauber-footer-actions").Filter(new LocatorFilterOptions { Has = page.Locator("[data-zauber-save]") });

    // A toast's title: it says what was saved, the item named (UI guide §6.7, ZA-781)
    private static ILocator ToastTitle(IPage page, string title) =>
        page.Locator(".zauber-toasts .zauber-toast-title").Filter(new LocatorFilterOptions { HasText = title });

    [Fact]
    public async Task CtrlS_saves_user_role_settings()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();

        // The user editor: Erin's name
        var userName = (await UserAsync(site.Data.EditorUserId))!.UserName!;
        try
        {
            await AdminPage.GotoAsync(page, $"/admin/users/edit/{site.Data.EditorUserId}");
            await SaveByKeysAsync(page, page.Locator("input[name=Name]"), userName, userName + " keys");
            await Assertions.Expect(ToastTitle(page, $"'{userName} keys' saved")).ToBeVisibleAsync();
            await WaitForStoredAsync(async () => (await UserAsync(site.Data.EditorUserId))?.UserName, userName + " keys");
        }
        finally
        {
            await site.Data.AsAdministratorAsync(async sp =>
            {
                var membership = sp.GetRequiredService<IMembershipService>();
                var user = await membership.GetUserAsync(new GetUserParameters { Id = site.Data.EditorUserId, Cached = false });
                if (user != null && user.UserName != userName)
                {
                    user.UserName = userName;
                    Assert.True((await membership.SaveUserAsync(new SaveUserParameters { User = user })).Success, "Erin's name was not put back");
                }

                return true;
            });
        }

        // The role editor: a role of its own, deleted when done
        var role = await site.Data.AsAdministratorAsync(async sp =>
            (await sp.GetRequiredService<IMembershipService>().SaveRoleAsync(new SaveRoleParameters
                { Role = new Role { Name = "Keys role", Icon = "badge" } })).Entity);
        Assert.NotNull(role);
        try
        {
            await AdminPage.GotoAsync(page, $"/admin/users/editrole/{role.Id}");
            await SaveByKeysAsync(page, page.Locator("input[name=Name]"), "Keys role", "Keys role renamed");
            await Assertions.Expect(ToastTitle(page, "'Keys role renamed' saved")).ToBeVisibleAsync();
            await WaitForStoredAsync(async () => (await RoleAsync(role.Id))?.Name, "Keys role renamed");
        }
        finally
        {
            await site.Data.AsAdministratorAsync(async sp =>
            {
                Assert.True((await sp.GetRequiredService<IMembershipService>().DeleteRoleAsync(
                    new DeleteRoleParameters { Id = role.Id })).Success, "The test's role was not deleted");
                return true;
            });
        }

        // Global settings: the site's name
        var siteName = (await SettingsAsync()).SiteName!;
        try
        {
            await AdminPage.GotoAsync(page, "/admin/settings/globalsettings");
            await SaveByKeysAsync(page, page.Locator("input[name=globalSettingsSiteName]"), siteName, siteName + " keys");
            await Assertions.Expect(ToastTitle(page, "Global settings saved")).ToBeVisibleAsync();
            await WaitForStoredAsync(async () => (await SettingsAsync()).SiteName, siteName + " keys");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            var settings = await SettingsAsync();
            if (settings.SiteName != siteName)
            {
                settings.SiteName = siteName;
                Assert.True(await site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IDataService>().SaveGlobalSettings(settings)),
                    "The site's name was not put back");
            }
        }

        // The content type editor: a type of its own (its name sets its alias), deleted when done
        var type = await site.Data.AsAdministratorAsync(async sp =>
            (await sp.GetRequiredService<IContentService>().SaveContentTypeAsync(new SaveContentTypeParameters
                { ContentType = new ContentType { Name = "Keys type", Alias = "keysType", Icon = "description" } })).Entity);
        Assert.NotNull(type);
        try
        {
            await AdminPage.GotoAsync(page, $"/admin/structure/updatecontentype/{type.Id}");
            await SaveByKeysAsync(page, page.Locator("input[name=Name]"), "Keys type", "Keys type renamed");
            await Assertions.Expect(ToastTitle(page, "'Keys type renamed' saved")).ToBeVisibleAsync();
            await WaitForStoredAsync(async () => (await TypeAsync(type.Id))?.Name, "Keys type renamed");
        }
        finally
        {
            await site.Data.AsAdministratorAsync(async sp =>
            {
                Assert.True((await sp.GetRequiredService<IContentService>().DeleteContentTypeAsync(
                    new DeleteContentTypeParameters { ContentTypeId = type.Id })).Success, "The test's content type was not deleted");
                return true;
            });
        }
    }

    // The page drawn with the stored value; its footer's hint and Save's keys; a new value typed, the focus left in
    // the box (its change not sent yet), then Ctrl S
    private static async Task SaveByKeysAsync(IPage page, ILocator field, string stored, string typed)
    {
        await field.WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
        await Assertions.Expect(field).ToHaveValueAsync(stored);

        var footer = Footer(page);
        await Assertions.Expect(footer.Locator(".zauber-footer-hint")).ToBeVisibleAsync();
        await Assertions.Expect(footer.Locator(".zauber-footer-hint")).ToHaveTextAsync("Ctrl S to save");
        await Assertions.Expect(footer.Locator("[data-zauber-save]")).ToHaveAttributeAsync("aria-keyshortcuts", "Control+S Meta+S");

        await field.FillAsync(typed);
        await Assertions.Expect(field).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Control+s");
        await AdminPage.AssertNoErrorAsync(page);
    }

    // The save is a round trip: read the stored value until it is the one typed, for 10 s at most
    private static async Task WaitForStoredAsync(Func<Task<string?>> read, string expected)
    {
        string? stored = null;
        for (var tries = 0; tries < 100; tries++)
        {
            stored = await read();
            if (stored == expected)
            {
                return;
            }

            await Task.Delay(100);
        }

        Assert.Equal(expected, stored);
    }

    private Task<User?> UserAsync(Guid id) =>
        site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IMembershipService>()
            .GetUserAsync(new GetUserParameters { Id = id, Cached = false }));

    private Task<Role?> RoleAsync(Guid id) =>
        site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IMembershipService>()
            .GetRoleAsync(new GetRoleParameters { Id = id }));

    private Task<ContentType?> TypeAsync(Guid id) =>
        site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IContentService>()
            .GetContentTypeAsync(new GetContentTypeParameters { Id = id }));

    // As stored, past the cache
    private Task<SettingsModel> SettingsAsync() =>
        site.Data.AsAdministratorAsync(async sp =>
            (await sp.GetRequiredService<IDataService>().GetGlobalDataAsync(new GetGlobalDataParameters
                { Alias = Constants.GlobalSettings, Cached = false }))?.GetValue<SettingsModel>() ?? new SettingsModel());
}
