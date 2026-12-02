using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Parameters;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Admin.E2E.Structure;

/// <summary>
/// The content type workspace (P5; UI-UX guide §6.14, §7.10; mock-ups types/t01-a, t05, t07-a, t20-a, t20-b): R5.1's
/// header band (Back, the icon, the name with its alias and description, the views, Actions) and the views' cards.
/// Its tests make types of their own and delete them, which changes the Structure tree, so they run with the tests
/// that change tree data (TreeDataChangesCollection). A partial class: each P5 task adds its own file.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public partial class TypeEditorTests(AdminSite site)
{
    private const string Head = ".zauber-ws-head";
    private const string NameBox = Head + " input.zauber-name-input";
    private const string Alias = Head + " .zauber-ws-meta .zauber-alias";

    [Fact]
    public async Task Create_type_rename_and_switch_views()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        Guid? created = null;
        try
        {
            await AdminPage.GotoAsync(page, "/admin/structure/createcontentype");
            await page.Locator(NameBox).WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);

            // A new type: Back to Structure, the icon tile, the name, its alias following it, four views, no Actions
            var back = page.Locator($"{Head} .zauber-ws-row > button").First;
            await Assertions.Expect(back).ToHaveAttributeAsync("aria-label", "Back to Structure");
            await Assertions.Expect(page.Locator($"{Head} button.zauber-ws-icon")).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator($"{Head} [data-zauber-actions]")).ToHaveCountAsync(0);
            var views = page.Locator($"{Head} .zauber-viewbar [role=radio]");
            var viewNames = views.Locator(".rz-button-text");
            await Assertions.Expect(viewNames).ToHaveTextAsync(["Design", "Structure", "Templates", "Settings"]);
            await Assertions.Expect(page.Locator($"{Head} h1")).ToHaveTextAsync("Create content type");

            await page.Locator(NameBox).FillAsync("Event listing");
            await Assertions.Expect(page.Locator($"{Alias} .zauber-alias-text")).ToHaveTextAsync("eventListing");
            await page.Locator(NameBox).FillAsync("Event list");
            await Assertions.Expect(page.Locator($"{Alias} .zauber-alias-text")).ToHaveTextAsync("eventList");
            await Assertions.Expect(page.Locator($"{Head} h1")).ToHaveTextAsync("Event list");

            // Saved: the page is the type's, with Actions; the stored alias is the one that followed the name
            await page.Locator("[data-zauber-save]").ClickAsync();
            await AdminPage.WaitForUrlAsync(page, url => url.Contains("/admin/structure/updatecontentype/", StringComparison.OrdinalIgnoreCase));
            created = Guid.Parse(page.Url[(page.Url.LastIndexOf('/') + 1)..]);
            await Assertions.Expect(page.Locator($"{Head} [data-zauber-actions]")).ToBeVisibleAsync();
            Assert.Equal("eventList", (await TypeAsync(created.Value))!.Alias);

            // Renamed after the save: the alias stays (RV-38)
            await page.Locator(NameBox).FillAsync("Event overview");
            await page.Locator(NameBox).BlurAsync();
            await Assertions.Expect(page.Locator($"{Alias} .zauber-alias-text")).ToHaveTextAsync("eventList");

            // The views: each shows its cards on the canvas and no tab strip; Design shows the tabs again
            await views.Nth(1).ClickAsync();
            await Assertions.Expect(views.Nth(1)).ToHaveAttributeAsync("aria-checked", "true");
            await Assertions.Expect(page.Locator($"{Head} .zauber-ws-tabs")).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".zauber-ws-inner .zauber-tabcard h2")).ToHaveTextAsync(["Structure"]);
            await Assertions.Expect(page.GetByText("Allowed at root", new() { Exact = true })).ToBeVisibleAsync();
            await views.Nth(2).ClickAsync();
            await Assertions.Expect(page.Locator(".zauber-ws-inner .zauber-tabcard h2")).ToHaveTextAsync(["Templates"]);
            await Assertions.Expect(page.Locator(".zauber-ws-inner .zauber-alert-info")).ToBeVisibleAsync();
            await views.Nth(3).ClickAsync();
            await Assertions.Expect(page.Locator(".zauber-ws-inner .zauber-tabcard h2")).ToHaveTextAsync(["Settings", "Details"]);
            await views.Nth(0).ClickAsync();
            await Assertions.Expect(page.Locator($"{Head} .zauber-ws-tools")).ToBeVisibleAsync();

            // The footer: Structure, the tree, the name as typed
            await Assertions.Expect(page.Locator(".zauber-ws > .zauber-footer-actions .rz-breadcrumb-item"))
                .ToHaveTextAsync(["Structure", "Content types", "Event overview"]);
            await AdminPage.AssertNoErrorAsync(page);

            // An element type has Design and Settings only
            // (The renamed type is not saved: leaving asks first, and the test discards)
            page.Dialog += (_, dialog) => _ = dialog.AcceptAsync();
            await AdminPage.GotoAsync(page, "/admin/structure/createelementtype");
            await page.Locator(NameBox).WaitForAsync();
            await Assertions.Expect(viewNames).ToHaveTextAsync(["Design", "Settings"]);
            await Assertions.Expect(page.Locator(".zauber-ws > .zauber-footer-actions .rz-breadcrumb-item"))
                .ToHaveTextAsync(["Structure", "Element types", "Create element type"]);
        }
        finally
        {
            if (created is { } id)
            {
                await DeleteTypeAsync(id);
            }
        }
    }

    [Fact]
    public async Task Renaming_saved_type_keeps_alias()
    {
        var type = await CreateTypeAsync("Alias keeper", "aliasKeeper");
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);

            // Locked: the lock button and the alias as text, with its tooltip
            var unlock = page.GetByRole(AriaRole.Button, new() { Name = "Unlock alias", Exact = true });
            await Assertions.Expect(page.Locator(Alias)).ToHaveAttributeAsync("title", "Alias is locked. Unlock to change it.");
            await Assertions.Expect(page.Locator($"{Alias} .zauber-alias-text")).ToHaveTextAsync("aliasKeeper");

            // A rename keeps the alias, and saves with it
            await page.Locator(NameBox).FillAsync("Alias keeper renamed");
            await page.Locator("[data-zauber-save]").ClickAsync();
            await WaitForStoredAsync(type.Id, t => t.Name == "Alias keeper renamed");
            Assert.Equal("aliasKeeper", (await TypeAsync(type.Id))!.Alias);
            await Assertions.Expect(page.Locator($"{Alias} .zauber-alias-text")).ToHaveTextAsync("aliasKeeper");

            // Unlocked: the open lock "Lock alias" and a mono box, focused with its text selected; typing replaces it
            await unlock.ClickAsync();
            var box = page.Locator($"{Alias} input.zauber-alias-input");
            await Assertions.Expect(box).ToBeFocusedAsync();
            Assert.Equal("aliasKeeper", await box.EvaluateAsync<string>("b => b.value.substring(b.selectionStart, b.selectionEnd)"));
            await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Lock alias", Exact = true })).ToBeVisibleAsync();
            await page.Keyboard.TypeAsync("keeperOfAliases");

            // Leaving the box locks it, with the new alias
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(box).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator($"{Alias} .zauber-alias-text")).ToHaveTextAsync("keeperOfAliases");

            // An emptied alias is made from the name; the lock button locks it too
            await unlock.ClickAsync();
            await Assertions.Expect(box).ToBeFocusedAsync();
            await box.FillAsync(string.Empty);
            await page.GetByRole(AriaRole.Button, new() { Name = "Lock alias", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator($"{Alias} .zauber-alias-text")).ToHaveTextAsync("aliasKeeperRenamed");

            // Saved with the alias changed (RB.8 carries it to the type's pages)
            await page.Locator("[data-zauber-save]").ClickAsync();
            await WaitForStoredAsync(type.Id, t => t.Alias == "aliasKeeperRenamed");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
        }
    }

    [Fact]
    public async Task Settings_shows_last_updated_by()
    {
        var type = await CreateTypeAsync("Updated by type", "updatedByType");
        try
        {
            var stored = (await TypeAsync(type.Id))!;
            Assert.NotNull(stored.LastUpdatedById);
            var user = await site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IMembershipService>()
                .GetUserAsync(new GetUserParameters { Id = stored.LastUpdatedById!.Value, Cached = false }));

            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);
            await page.Locator($"{Head} .zauber-viewbar [role=radio]").Filter(new() { HasText = "Settings" }).ClickAsync();

            // Details: Created as the date only; Last updated when, and by whom
            var created = page.Locator("[data-zauber-type-info=created]");
            await Assertions.Expect(created).ToHaveTextAsync(new Regex(@"^\d{1,2} \w{3} \d{4}$"));
            var updated = page.Locator("[data-zauber-type-info=updated]");
            await Assertions.Expect(updated).ToHaveTextAsync(new Regex($", by {Regex.Escape(user!.Name!)}$"));

            // A save from the page is the new Last updated, still by its maker
            await page.Locator(NameBox).FillAsync("Updated by type saved");
            await page.Locator("[data-zauber-save]").ClickAsync();
            await WaitForStoredAsync(type.Id, t => t.Name == "Updated by type saved");
            await Assertions.Expect(updated).ToHaveTextAsync(new Regex($"^(now|\\d+ seconds? ago|a few seconds ago|.*), by {Regex.Escape(user.Name!)}$"));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
        }
    }

    // ZA-1061, ZA-1062, ZA-1065: an alias left as it was keeps its case (aliases made before R5.1 kept the name's, as
    // "LegacyAlias"); one typed is cleaned keeping its case, also when Ctrl S saves from the box; the lock button keeps
    // the focus when it locks
    [Fact]
    public async Task ZA1061_unlocking_an_alias_and_leaving_it_keeps_it_and_a_save_cleans_a_typed_one()
    {
        var type = await CreateTypeAsync("Legacy alias", "LegacyAlias");
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);
            var box = page.Locator($"{Alias} input.zauber-alias-input");

            // Unlocked and left as it was: kept, not made camel case
            await page.GetByRole(AriaRole.Button, new() { Name = "Unlock alias", Exact = true }).ClickAsync();
            await Assertions.Expect(box).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(page.Locator($"{Alias} .zauber-alias-text")).ToHaveTextAsync("LegacyAlias");

            // The lock button locks and keeps the focus (one button across both states)
            var lockButton = page.Locator($"{Alias} button.zauber-alias-lock");
            await lockButton.ClickAsync();
            await Assertions.Expect(box).ToBeFocusedAsync();
            await lockButton.ClickAsync();
            await Assertions.Expect(lockButton).ToBeFocusedAsync();
            await Assertions.Expect(lockButton).ToHaveAttributeAsync("aria-label", "Unlock alias");
            await Assertions.Expect(page.Locator($"{Alias} .zauber-alias-text")).ToHaveTextAsync("LegacyAlias");

            // Typed and saved by Ctrl S from the box: cleaned (no spaces or "!"), its case kept
            await lockButton.ClickAsync();
            await Assertions.Expect(box).ToBeFocusedAsync();
            await page.Keyboard.TypeAsync("Legacy page!");
            await Assertions.Expect(box).ToHaveValueAsync("Legacy page!");
            await page.Keyboard.PressAsync("Control+s");
            await WaitForStoredAsync(type.Id, t => t.Alias == "Legacypage");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
        }
    }

    // The type's page, drawn
    private static async Task OpenAsync(IPage page, Guid id)
    {
        await AdminPage.GotoAsync(page, $"/admin/structure/updatecontentype/{id}");
        await page.Locator(NameBox).WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
    }

    // A content type of the test's own, saved by the administrator, with one "Content" tab
    private Task<ContentType> CreateTypeAsync(string name, string alias, Action<ContentType>? shape = null) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var type = new ContentType { Name = name, Alias = alias, Icon = "article" };
            type.Tabs.Add(new Tab { Name = "Content", SortOrder = 1 });
            shape?.Invoke(type);
            var result = await sp.GetRequiredService<IContentService>()
                .SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = type });
            Assert.True(result.Success, string.Join("; ", result.Messages.Select(m => m.Message)));
            return result.Entity!;
        });

    private Task<ContentType?> TypeAsync(Guid id) =>
        site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IContentService>()
            .GetContentTypeAsync(new GetContentTypeParameters { Id = id }));

    private Task DeleteTypeAsync(Guid id) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var result = await sp.GetRequiredService<IContentService>()
                .DeleteContentTypeAsync(new DeleteContentTypeParameters { ContentTypeId = id });
            Assert.True(result.Success, "The test's content type was not deleted");
            return true;
        });

    // A save is a round trip: read the stored type until it is as expected, for 10 s at most
    private async Task WaitForStoredAsync(Guid id, Func<ContentType, bool> done)
    {
        for (var tries = 0; tries < 100; tries++)
        {
            if (await TypeAsync(id) is { } stored && done(stored))
            {
                return;
            }

            await Task.Delay(100);
        }

        var last = await TypeAsync(id);
        Assert.Fail($"The type was not saved as expected (stored: {last?.Name}, alias {last?.Alias})");
    }
}
