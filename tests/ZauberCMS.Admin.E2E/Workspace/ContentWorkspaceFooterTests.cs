using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// The content workspace's footer (R3.6, R3.21, R3.7; UI-UX guide §6.8, §7.3; mock-ups 03-workspace-content, 02d,
/// workspace/c02-a): the breadcrumb, "Ctrl S to save", Save, and Save and publish with its ▾ menu of only the real
/// items (Publish with descendants… on every saved page, Clear changes with a saved draft, Unpublish when published),
/// opening upward, by mouse and keyboard.
/// </summary>
public partial class ContentWorkspaceTests
{
    private const string Footer = ".zauber-ws > .zauber-footer-actions";
    private const string SaveButton = Footer + " [data-zauber-save]";
    private const string PublishButton = Footer + " .zauber-publish-main";
    private const string MenuToggle = Footer + " .zauber-publish-toggle";
    private const string Menu = Footer + " .zauber-publish-menu";
    private const string MenuItemTexts = Menu + " [role=menuitem] > span";
    private const string PublishWithDescendants = "Publish with descendants…";

    [Fact]
    public async Task Save_draft_then_publish_then_unpublish()
    {
        var created = await site.Data.CreatePageAsync("Footer draft", site.Data.LegalId, published: false);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenAsync(context, created.Id);

            // The breadcrumb: the Content section, the ancestors, then the page; the hint; a page never published has
            // only Publish with descendants… in its ▾ (nothing to clear, nothing to unpublish; R3.13)
            await Assertions.Expect(page.Locator($"{Footer} .rz-breadcrumb-item"))
                .ToHaveTextAsync(["Content", "Home", "Legal", "Footer draft"]);
            await Assertions.Expect(page.Locator($"{Footer} .rz-breadcrumb-item").Last.Locator("a")).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator($"{Footer} .zauber-footer-hint")).ToHaveTextAsync("Ctrl S to save");
            await Assertions.Expect(page.Locator(Badge)).ToHaveTextAsync("Not published");
            await page.Locator(MenuToggle).ClickAsync();
            await Assertions.Expect(page.Locator(MenuItemTexts)).ToHaveTextAsync([PublishWithDescendants]);
            await page.Keyboard.PressAsync("Escape");

            // Save: the page as a draft, still not published; the button says so for 2 s
            await Heading(page).FillAsync("Footer draft, saved");
            await page.Locator(SaveButton).ClickAsync();
            await Assertions.Expect(page.Locator(SaveButton)).ToHaveAccessibleNameAsync("Saved");
            var stored = await site.Data.GetPageAsync(created.Id);
            Assert.False(stored!.Published);
            Assert.Equal("Footer draft, saved", Value(stored, "heading"));
            await Assertions.Expect(page.Locator(SaveButton)).ToHaveAccessibleNameAsync("Save");

            // Save and publish: "Published" for 2 s, the status, the stored page
            await page.Locator(PublishButton).ClickAsync();
            await Assertions.Expect(page.Locator(PublishButton)).ToHaveAccessibleNameAsync("Published");
            await Assertions.Expect(page.Locator(Badge)).ToHaveTextAsync("Published");
            Assert.True((await site.Data.GetPageAsync(created.Id))!.Published);

            // The ▾ now has Unpublish too (no saved draft); it takes the page off the site
            await Assertions.Expect(page.Locator(MenuToggle)).ToHaveAttributeAsync("aria-expanded", "false");
            await page.Locator(MenuToggle).ClickAsync();
            await Assertions.Expect(page.Locator(MenuItemTexts)).ToHaveTextAsync([PublishWithDescendants, "Unpublish"]);
            await page.Locator(Menu).GetByRole(AriaRole.Menuitem, new() { Name = "Unpublish" }).ClickAsync();
            await Assertions.Expect(page.Locator(Badge)).ToHaveTextAsync("Not published");
            await page.Locator(MenuToggle).ClickAsync();
            await Assertions.Expect(page.Locator(MenuItemTexts)).ToHaveTextAsync([PublishWithDescendants]);
            Assert.False((await site.Data.GetPageAsync(created.Id))!.Published);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(created.Id);
        }
    }

    // R3.21 (c02-a): a saved draft over the published page is "Published, with changes", and Clear changes in the ▾
    // (only then) drops the draft, so the page shows its published version again
    [Fact]
    public async Task Saved_draft_over_published_shows_pending_changes_and_clear_reverts()
    {
        const string name = "Footer pending";
        var created = await site.Data.CreatePageAsync(name, site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenAsync(context, created.Id);
            await page.Locator(MenuToggle).ClickAsync();
            await Assertions.Expect(page.Locator(MenuItemTexts)).ToHaveTextAsync([PublishWithDescendants, "Unpublish"]);
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(page.Locator(Menu)).ToHaveCountAsync(0);

            await Heading(page).FillAsync("A draft heading");
            await page.Locator(SaveButton).ClickAsync();
            await Assertions.Expect(page.Locator(Badge)).ToHaveTextAsync("Published, with changes");
            await Assertions.Expect(page.Locator(Badge)).ToHaveClassAsync(new Regex("rz-badge-warning"));
            var stored = await site.Data.GetPageAsync(created.Id);
            Assert.Equal(name, Value(stored!, "heading"));
            Assert.Equal("A draft heading", Value(stored!.UnpublishedContent!.JsonContent, "heading"));

            await page.Locator(MenuToggle).ClickAsync();
            await Assertions.Expect(page.Locator(MenuItemTexts)).ToHaveTextAsync([PublishWithDescendants, "Clear changes", "Unpublish"]);
            await page.Locator(Menu).GetByRole(AriaRole.Menuitem, new() { Name = "Clear changes" }).ClickAsync();

            await Assertions.Expect(page.Locator(Badge)).ToHaveTextAsync("Published");
            await Assertions.Expect(Heading(page)).ToHaveValueAsync(name);
            Assert.Null((await site.Data.GetPageAsync(created.Id))!.UnpublishedContent);
            await page.Locator(MenuToggle).ClickAsync();
            await Assertions.Expect(page.Locator(MenuItemTexts)).ToHaveTextAsync([PublishWithDescendants, "Unpublish"]);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(created.Id);
        }
    }

    // R3.6 (guide §6.8, §9): the ▾ menu by keyboard, opening upward at the end of Save and publish; Clear changes
    // brings the published version back and the focus goes back to the ▾
    [Fact]
    public async Task Clear_changes_restores_published()
    {
        const string name = "Footer clear";
        var created = await site.Data.CreatePageAsync(name, site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenAsync(context, created.Id);
            await Heading(page).FillAsync("Changes to clear");
            await page.Locator(SaveButton).ClickAsync();
            await Assertions.Expect(page.Locator(Badge)).ToHaveTextAsync("Published, with changes");

            // Alt+Down on Save and publish opens the menu on its first item; it sits above the button, its end at the
            // ▾'s end
            await page.Locator(PublishButton).FocusAsync();
            await page.Keyboard.PressAsync("Alt+ArrowDown");
            var items = page.Locator(Menu).GetByRole(AriaRole.Menuitem);
            await Assertions.Expect(items.First).ToBeFocusedAsync();
            await Assertions.Expect(page.Locator(MenuToggle)).ToHaveAttributeAsync("aria-expanded", "true");
            var menu = (await page.Locator(Menu).BoundingBoxAsync())!;
            var toggle = (await page.Locator(MenuToggle).BoundingBoxAsync())!;
            Assert.True(menu.Y + menu.Height <= toggle.Y, "The menu opens upward from the footer");
            Assert.Equal(toggle.X + toggle.Width, menu.X + menu.Width, 1);

            // Down and Up move round it; Escape closes it and the focus is on the ▾
            await Assertions.Expect(items).ToHaveCountAsync(3);
            await page.Keyboard.PressAsync("ArrowDown");
            await Assertions.Expect(items.Nth(1)).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("ArrowDown");
            await page.Keyboard.PressAsync("ArrowDown");
            await Assertions.Expect(items.First).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("ArrowUp");
            await Assertions.Expect(items.Nth(2)).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(page.Locator(Menu)).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(MenuToggle)).ToBeFocusedAsync();
            await Assertions.Expect(page.Locator(MenuToggle)).ToHaveAttributeAsync("aria-expanded", "false");

            // Enter on the ▾, Down and Enter on Clear changes: the published version, no draft, the focus back on the ▾
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(items.First).ToBeFocusedAsync();
            await Assertions.Expect(items.First).ToHaveAccessibleNameAsync(PublishWithDescendants);
            await page.Keyboard.PressAsync("ArrowDown");
            await Assertions.Expect(items.Nth(1)).ToHaveAccessibleNameAsync("Clear changes");
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(Badge)).ToHaveTextAsync("Published");
            await Assertions.Expect(Heading(page)).ToHaveValueAsync(name);
            await Assertions.Expect(page.Locator(MenuToggle)).ToBeFocusedAsync();
            Assert.Null((await site.Data.GetPageAsync(created.Id))!.UnpublishedContent);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(created.Id);
        }
    }

    // R3.7: Ctrl S saves as Save does, with what is typed in the field that still has the focus
    [Fact]
    public async Task CtrlS_saves_draft()
    {
        var created = await site.Data.CreatePageAsync("Footer keys", site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenAsync(context, created.Id);
            await Assertions.Expect(page.Locator(SaveButton)).ToHaveAttributeAsync("aria-keyshortcuts", "Control+S Meta+S");

            await Heading(page).FillAsync("Saved by the keys");
            await page.Keyboard.PressAsync("Control+s");
            await Assertions.Expect(page.Locator(SaveButton)).ToHaveAccessibleNameAsync("Saved");
            await Assertions.Expect(page.Locator(Badge)).ToHaveTextAsync("Published, with changes");
            var stored = await site.Data.GetPageAsync(created.Id);
            Assert.Equal("Saved by the keys", Value(stored!.UnpublishedContent!.JsonContent, "heading"));
            await Assertions.Expect(Heading(page)).ToBeFocusedAsync();

            await Assertions.Expect(page.Locator(SaveButton)).ToHaveAccessibleNameAsync("Save");

            // A side panel over the page (Copy): its footer has no hint and no Ctrl S, and Ctrl S leaves the page alone
            await page.Locator($"{Head} [data-zauber-actions]").ClickAsync();
            await page.Locator(".rz-context-menu .rz-navigation-item-text").GetByText("Copy…", new() { Exact = true }).ClickAsync();
            var panel = page.Locator("[data-zauber-panel]");
            await Assertions.Expect(panel.Locator(".zauber-footer-actions")).ToBeVisibleAsync();
            await Assertions.Expect(panel.Locator(".zauber-footer-hint, [data-zauber-save]")).ToHaveCountAsync(0);
            await page.Keyboard.PressAsync("Control+s");
            await page.WaitForTimeoutAsync(600);
            await Assertions.Expect(page.Locator(SaveButton)).ToHaveAccessibleNameAsync("Save");
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(panel).ToHaveCountAsync(0);

            // With a dialog open over the page, Ctrl S leaves the page alone
            await Heading(page).FillAsync("Not saved under a dialog");
            await page.Locator(".zauber-ws-head").GetByRole(AriaRole.Button, new() { Name = "Back to Legal" }).ClickAsync();
            await Assertions.Expect(page.GetByRole(AriaRole.Dialog, new() { Name = "Discard unsaved changes?" })).ToBeVisibleAsync();
            await page.Keyboard.PressAsync("Control+s");
            await page.WaitForTimeoutAsync(600);
            await Assertions.Expect(page.Locator(SaveButton)).ToHaveAccessibleNameAsync("Save");
            await page.GetByRole(AriaRole.Button, new() { Name = "Keep editing" }).ClickAsync();
            stored = await site.Data.GetPageAsync(created.Id);
            Assert.Equal("Saved by the keys", Value(stored!.UnpublishedContent!.JsonContent, "heading"));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(created.Id);
        }
    }

    // ZA-820: a Save and publish the server refuses (here a name longer than its column, D281) of a page never
    // published said "Published" and offered Unpublish: the status and the ▾ read from the copy the save had marked
    // published. They say what is stored
    [Fact]
    public async Task Refused_publish_keeps_the_status_as_stored()
    {
        var created = await site.Data.CreatePageAsync("Footer refused", site.Data.LegalId, published: false);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenAsync(context, created.Id);
            var name = page.Locator($"{Head} input.zauber-name-input");
            await name.FillAsync(new string('x', 1001));
            await name.PressAsync("Tab");
            await page.Locator(PublishButton).ClickAsync();
            // Refused: said under the name or in the "Not saved" toast
            await Assertions.Expect(page.Locator($"{Head} .zauber-ws-message .zauber-field-message, .rz-notification-item").First)
                .ToBeVisibleAsync();
            await Assertions.Expect(page.Locator(PublishButton)).ToHaveAccessibleNameAsync("Save and publish");

            await Assertions.Expect(page.Locator(Badge)).ToHaveTextAsync("Not published");
            await page.Locator(MenuToggle).ClickAsync();
            await Assertions.Expect(page.Locator(MenuItemTexts)).ToHaveTextAsync([PublishWithDescendants]);
            Assert.False((await site.Data.GetPageAsync(created.Id))!.Published);
        }
        finally
        {
            await site.Data.DeletePageAsync(created.Id);
        }
    }

    // RV-24, RV-225: plain Save and publish is refused while the parent isn't published, as Umbraco refuses it
    // (ContentPublishTests.Publish_refused_when_parent_not_published, Core). Not a field's problem, so no summary: the
    // "Not saved" toast gives the reason, as Umbraco's notification does; the status and the ▾ say what is stored
    [Fact]
    public async Task Publish_under_unpublished_parent_is_refused()
    {
        var parent = await site.Data.CreatePageAsync("Footer parent draft", site.Data.LegalId, published: false);
        var child = await site.Data.CreatePageAsync("Footer child", parent.Id, published: false);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenAsync(context, child.Id);
            await Heading(page).FillAsync("Not to be saved");
            await page.Locator(PublishButton).ClickAsync();

            var toast = page.Locator(".zauber-toasts .zauber-toast.err");
            await Assertions.Expect(toast.Locator(".zauber-toast-title")).ToHaveTextAsync("Not saved");
            await Assertions.Expect(toast).ToContainTextAsync(
                "Footer child can't be published because its parent page, Footer parent draft, isn't published. Publish that page first.");
            await Assertions.Expect(page.Locator(PublishButton)).ToHaveAccessibleNameAsync("Save and publish");
            await Assertions.Expect(page.Locator(Badge)).ToHaveTextAsync("Not published");
            await Assertions.Expect(page.Locator(".zauber-ws .zauber-form-errors")).ToHaveCountAsync(0);
            await page.Locator(MenuToggle).ClickAsync();
            await Assertions.Expect(page.Locator(MenuItemTexts)).ToHaveTextAsync([PublishWithDescendants]);

            // Nothing was saved: neither the publish nor the edit
            var stored = await site.Data.GetPageAsync(child.Id);
            Assert.False(stored!.Published);
            Assert.Equal("Footer child", Value(stored, "heading"));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(parent.Id);
        }
    }

    private static async Task<IPage> OpenAsync(IBrowserContext context, Guid id)
    {
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{id}");
        await page.Locator($"{Head} input.zauber-name-input").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
        return page;
    }

    // The Content tab's first box, the page's Heading
    private static ILocator Heading(IPage page) =>
        page.Locator(".zauber-ws-scroll [role=tabpanel]:visible input.rz-textbox").First;

    private static string? Value(ZauberCMS.Core.Content.Models.Content content, string alias) =>
        content.PropertyData.FirstOrDefault(p => p.Alias == alias)?.Value;
}
