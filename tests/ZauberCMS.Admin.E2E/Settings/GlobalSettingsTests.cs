using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.RecycleBin;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Core;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Data.Parameters;
using ZauberCMS.Core.Extensions;
using SettingsModel = ZauberCMS.Core.Settings.GlobalSettings;

namespace ZauberCMS.Admin.E2E.Settings;

/// <summary>
/// Roadmap R7.1 (guide §7.10 H02; mock-ups <c>screens-05-12/s11-a</c>, <c>admin/p06-a</c>, <c>p06-b</c>, <c>p06-c</c>,
/// <c>p22-a</c>; RV-43): Global settings on the one editor surface. The header band with the page's title and its
/// General | Media | Identity tabs, a card per tab, the footer's breadcrumb and Save; API keys as the key/value grid;
/// the numbers with their units; the lists with their examples; the warning when the admin IP list as edited leaves
/// out the address the admin is using. The tests change the site's settings and put them back, so they run alone
/// (TreeDataChangesCollection).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class GlobalSettingsTests(AdminSite site)
{
    private const string Path = "/admin/settings/globalsettings";

    private static ILocator Tab(IPage page, string name) =>
        page.Locator(".zauber-ws-tabs [role=tab]").Filter(new LocatorFilterOptions { HasText = name });

    private static ILocator ToastTitle(IPage page, string title) =>
        page.Locator(".zauber-toasts .zauber-toast-title").Filter(new LocatorFilterOptions { HasText = title });

    // The row of a property, by its label
    private static ILocator Row(IPage page, string label) =>
        page.Locator(".zauber-prop").Filter(new LocatorFilterOptions
        {
            Has = page.Locator(".zauber-prop-label").GetByText(label, new LocatorGetByTextOptions { Exact = true })
        });

    [Fact]
    public async Task Change_setting_saves_and_reloads()
    {
        var before = await SettingsAsync();
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, Path);

            // The header band: the title, then the three tabs in it; the footer's breadcrumb, Ctrl S and Save
            await Assertions.Expect(page.Locator(".zauber-ws-head h1")).ToHaveTextAsync("Global settings");
            await Assertions.Expect(page.Locator(".zauber-ws-tabs [role=tablist]")).ToHaveAttributeAsync("aria-label", "Global settings tabs");
            await Assertions.Expect(page.Locator(".zauber-ws-tabs [role=tab]")).ToHaveTextAsync(["General", "Media", "Identity"]);
            await Assertions.Expect(page.Locator(".zauber-footer-actions .rz-breadcrumb")).ToContainTextAsync("Settings");
            await Assertions.Expect(page.Locator(".zauber-footer-actions .rz-breadcrumb")).ToContainTextAsync("Global settings");
            await Assertions.Expect(page.Locator(".zauber-footer-actions .zauber-footer-hint")).ToBeVisibleAsync();

            // General: Site name is not required (no star), the API keys are the key/value grid with Add last
            var siteName = page.Locator("input[name=globalSettingsSiteName]");
            await Assertions.Expect(siteName).ToHaveValueAsync(before.SiteName ?? string.Empty);
            await Assertions.Expect(Row(page, "Site name").Locator(".zauber-required-mark")).ToHaveCountAsync(0);
            var keys = page.Locator(".zauber-apikeys");
            await Assertions.Expect(keys.Locator(".zauber-apikey-head")).ToHaveTextAsync("NameValue");
            await Assertions.Expect(keys.Locator(".zauber-apikey.is-add button .rz-button-text")).ToHaveTextAsync("Add");
            await RecycleBinPageTests.AssertNoAxeViolationsAsync(page);
            await siteName.FillAsync("Fenwick Hale Architects (E2E)");

            // An API key added, with its value; Enter in the new key's boxes adds it
            await keys.GetByLabel("New API key name").FillAsync("E2eMapKey");
            await keys.GetByLabel("New API key value").FillAsync("secret-e2e");
            await keys.GetByLabel("New API key value").PressAsync("Enter");
            await Assertions.Expect(keys.Locator(".zauber-apikey:not(.is-add):not(.zauber-apikey-head) input").First).ToHaveValueAsync("E2eMapKey");
            // The new key's boxes empty again, the focus in its name for the next one (ZA-1105)
            await Assertions.Expect(keys.GetByLabel("New API key name")).ToHaveValueAsync(string.Empty);
            await Assertions.Expect(keys.GetByLabel("New API key value")).ToHaveValueAsync(string.Empty);
            await Assertions.Expect(keys.GetByLabel("New API key name")).ToBeFocusedAsync();

            // Media: each number as wide as the label column, its unit beside it, the size in larger units with it
            await Tab(page, "Media").ClickAsync();
            var upload = Row(page, "Max upload file size");
            await Assertions.Expect(upload).ToBeVisibleAsync();
            await Assertions.Expect(upload.Locator(".zauber-setting-unit")).ToHaveTextAsync(
                new System.Text.RegularExpressions.Regex("^bytes · \\d+(\\.\\d)? MB$"));
            await Assertions.Expect(Row(page, "Max image size").Locator(".zauber-setting-unit")).ToHaveTextAsync("pixels");
            var image = page.Locator("input#globalSettingsMaxImageSize, [name=globalSettingsMaxImageSize] input").First;
            await image.FillAsync("2400");
            await image.PressAsync("Tab");
            var types = Row(page, "Allowed file types");
            await Assertions.Expect(types.GetByLabel("New value")).ToHaveAttributeAsync("placeholder", ".gif");
            await RecycleBinPageTests.AssertNoAxeViolationsAsync(page);

            // Identity: an admin email address added to its list (its example: name@example.com)
            await Tab(page, "Identity").ClickAsync();
            var emails = Row(page, "Admin email addresses");
            var newEmail = emails.GetByLabel("New value");
            await Assertions.Expect(newEmail).ToHaveAttributeAsync("placeholder", "name@example.com");
            await newEmail.FillAsync("e2e-admin@example.com");
            await emails.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Add", Exact = true }).ClickAsync();
            await Assertions.Expect(emails.Locator(".zauber-list-values input").Last).ToHaveValueAsync("e2e-admin@example.com");
            await Assertions.Expect(Row(page, "Allowed admin IP addresses").GetByLabel("New value"))
                .ToHaveAttributeAsync("placeholder", "203.0.113.7");
            await RecycleBinPageTests.AssertNoAxeViolationsAsync(page);

            // Save: busy, then "Saved", the toast; what was stored is what the page shows after a reload
            await page.Locator(".zauber-footer-actions [data-zauber-save]").ClickAsync();
            await Assertions.Expect(ToastTitle(page, "Global settings saved")).ToBeVisibleAsync();
            var stored = await SettingsAsync();
            Assert.Equal("Fenwick Hale Architects (E2E)", stored.SiteName);
            Assert.Equal(2400, stored.MaxImageSizeInPixels);
            Assert.Contains("e2e-admin@example.com", stored.AdminEmailAddresses);
            Assert.Equal("secret-e2e", stored.ApiKeys["E2eMapKey"]);

            await page.ReloadAsync();
            await AdminPage.WaitForShellAsync(page);
            await Assertions.Expect(page.Locator("input[name=globalSettingsSiteName]")).ToHaveValueAsync("Fenwick Hale Architects (E2E)");
            // A saved key's value is never sent back: its box is empty, with the "Saved" example
            var savedKey = page.Locator(".zauber-apikey").Filter(new LocatorFilterOptions
            {
                Has = page.Locator("input[aria-label='New value for the API key E2eMapKey']")
            });
            await Assertions.Expect(savedKey.Locator(".zauber-apikey-value input")).ToHaveValueAsync(string.Empty);
            await Assertions.Expect(savedKey.Locator(".zauber-apikey-value input")).ToHaveAttributeAsync("placeholder",
                "Saved: type a new value to replace it");
            await Tab(page, "Media").ClickAsync();
            await Assertions.Expect(page.Locator("input#globalSettingsMaxImageSize, [name=globalSettingsMaxImageSize] input").First)
                .ToHaveValueAsync("2400");
            await Tab(page, "Identity").ClickAsync();
            await Assertions.Expect(Row(page, "Admin email addresses").Locator(".zauber-list-values input").Last)
                .ToHaveValueAsync("e2e-admin@example.com");

            // The API key removed with its trash button; the focus goes on, not to the page
            await Tab(page, "General").ClickAsync();
            await savedKey.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Remove the API key E2eMapKey" }).ClickAsync();
            await Assertions.Expect(savedKey).ToHaveCountAsync(0);
            Assert.NotEqual("BODY", await page.EvaluateAsync<string>("() => document.activeElement.tagName"));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IDataService>().SaveGlobalSettings(before));
        }
    }

    [Fact]
    public async Task Ip_list_without_own_address_warns()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, Path);
        await Tab(page, "Identity").ClickAsync();

        var row = Row(page, "Allowed admin IP addresses");
        var group = row.Locator("[role=group]");
        var warning = page.Locator("#globalSettingsAllowedAdminIpAddressesWarning");
        // The region is there from the start (role status), with nothing in it while the list is empty
        await Assertions.Expect(warning).ToHaveAttributeAsync("role", "status");
        await Assertions.Expect(warning.Locator(".zauber-alert")).ToHaveCountAsync(0);
        await Assertions.Expect(group).ToHaveAttributeAsync("aria-describedby", "globalSettingsAllowedAdminIpAddressesDescription");

        // An address that is not this browser's: the warning names the address the admin is using (the site runs
        // on 127.0.0.1), live, and the list's group is described by it
        var add = row.GetByLabel("New value");
        await add.FillAsync("203.0.113.7");
        await add.PressAsync("Enter");
        // Added, the new value's box empty again for the next one
        await Assertions.Expect(row.Locator(".zauber-list-values input")).ToHaveCountAsync(1);
        await Assertions.Expect(add).ToHaveValueAsync(string.Empty);
        await Assertions.Expect(add).ToBeFocusedAsync();
        await Assertions.Expect(warning.Locator(".zauber-alert-text")).ToHaveTextAsync(
            "Your address, 127.0.0.1, isn't in the list. Once you save, you can't open the admin from here.");
        await Assertions.Expect(warning.Locator(".zauber-alert strong")).ToHaveTextAsync("Your address, 127.0.0.1, isn't in the list.");
        await Assertions.Expect(group).ToHaveAttributeAsync("aria-describedby",
            "globalSettingsAllowedAdminIpAddressesDescription globalSettingsAllowedAdminIpAddressesWarning");
        await RecycleBinPageTests.AssertNoAxeViolationsAsync(page);

        // Your own address added: no warning
        await add.FillAsync("127.0.0.1");
        await add.PressAsync("Enter");
        await Assertions.Expect(warning.Locator(".zauber-alert")).ToHaveCountAsync(0);

        // Edited away again (the value's own box): the warning is back as it changes
        var own = row.Locator(".zauber-list-values input").Last;
        await own.FillAsync("127.0.0.2");
        await own.PressAsync("Tab");
        await Assertions.Expect(warning.Locator(".zauber-alert")).ToContainTextAsync("Your address, 127.0.0.1");

        // The list emptied: any address can open the admin, so no warning
        var removes = row.Locator(".zauber-list-values [data-zauber-remove]");
        for (var left = await removes.CountAsync(); left > 0; left--)
        {
            await removes.First.ClickAsync();
            await Assertions.Expect(removes).ToHaveCountAsync(left - 1);
        }

        await Assertions.Expect(warning.Locator(".zauber-alert")).ToHaveCountAsync(0);
        // Nothing was saved: the stored list is still empty, so the admin stays open
        Assert.Empty((await SettingsAsync()).AllowedAdminIpAddress);
        await AdminPage.AssertNoErrorAsync(page);
    }

    private Task<SettingsModel> SettingsAsync() =>
        site.Data.AsAdministratorAsync(async sp =>
            (await sp.GetRequiredService<IDataService>().GetGlobalDataAsync(new GetGlobalDataParameters
                { Alias = Constants.GlobalSettings, Cached = false }))?.GetValue<SettingsModel>() ?? new SettingsModel());
}
