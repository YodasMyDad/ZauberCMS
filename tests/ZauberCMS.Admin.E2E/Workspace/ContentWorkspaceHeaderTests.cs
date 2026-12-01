using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// The content workspace (UI-UX guide §6.14, §7.3; mock-ups 03-workspace-content, 02d-shell-mobile-390-workspace,
/// workspace/c02): R3.4's header band (Back, the type's icon, the name with its status, the Content | Info views,
/// Actions, the content type's tabs inside the band) and R3.5's cards and property rows. Its tests add pages of their
/// own (under Legal), so they run with the tree tests that do (TreeDataChangesCollection). A partial class: each P3 part
/// adds its own file.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public partial class ContentWorkspaceTests(AdminSite site)
{
    private const string Head = ".zauber-ws-head";
    private const string Badge = ".zauber-ws-name .zauber-status-badge";

    [Fact]
    public async Task Rename_and_switch_views()
    {
        const string name = "Workspace header";
        var created = await site.Data.CreatePageAsync(name, site.Data.LegalId);
        var parent = await site.Data.GetPageAsync(site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{created.Id}");
            var nameBox = page.Locator($"{Head} input.zauber-name-input");
            await nameBox.WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);

            // The band: Back to the parent, the type's icon, the name (its tooltip on its box), Published, the views
            // and Actions in one 64px row, the content type's tabs under it inside the band
            var back = page.Locator($"{Head} .zauber-ws-row > button").First;
            await Assertions.Expect(back).ToHaveAttributeAsync("aria-label", $"Back to {parent!.Name}");
            await Assertions.Expect(back).ToHaveAttributeAsync("title", $"Back to {parent.Name}");
            await Assertions.Expect(page.Locator($"{Head} .zauber-ws-icon")).ToBeVisibleAsync();
            await Assertions.Expect(nameBox).ToHaveValueAsync(name);
            await Assertions.Expect(page.Locator($"{Head} .zauber-ws-name-box")).ToHaveAttributeAsync("title", name);
            await Assertions.Expect(page.Locator(Badge)).ToHaveTextAsync("Published");
            await Assertions.Expect(page.Locator(Badge)).ToHaveClassAsync(new Regex("rz-badge-success"));
            await Assertions.Expect(page.Locator($"{Head} .zauber-unsaved-status")).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator($"{Head} [data-zauber-actions]")).ToBeVisibleAsync();
            var row = (await page.Locator($"{Head} .zauber-ws-row").BoundingBoxAsync())!;
            Assert.Equal(64, row.Height, 1);
            var tabs = page.Locator($"{Head} .zauber-ws-tabs [role=tab]");
            await Assertions.Expect(tabs).ToHaveTextAsync(["Content", "Settings", "SEO"]);
            await Assertions.Expect(page.Locator($"{Head} .zauber-ws-tabs [role=tablist]"))
                .ToHaveAttributeAsync("aria-label", "Content type tabs");

            // One card per tab on the canvas, the selected tab's shown and labelled by its tab; the required Heading
            // has its star
            var shown = page.Locator(".zauber-ws-scroll [role=tabpanel]:visible");
            await Assertions.Expect(shown).ToHaveCountAsync(1);
            await Assertions.Expect(shown.Locator(".rz-card.zauber-tabcard")).ToHaveCountAsync(1);
            await Assertions.Expect(shown).ToHaveAttributeAsync("aria-labelledby", (await tabs.Nth(0).GetAttributeAsync("id"))!);
            await Assertions.Expect(shown.Locator(".zauber-prop-label").First).ToContainTextAsync("Heading");
            await Assertions.Expect(shown.Locator(".zauber-prop-label .zauber-required-mark").First).ToBeVisibleAsync();

            // Another tab: its card, labelled by it
            await tabs.Nth(1).ClickAsync();
            await Assertions.Expect(tabs.Nth(1)).ToHaveAttributeAsync("aria-selected", "true");
            await Assertions.Expect(shown).ToHaveAttributeAsync("aria-labelledby", (await tabs.Nth(1).GetAttributeAsync("id"))!);
            await Assertions.Expect(shown.Locator(".zauber-prop-label").First).ToContainTextAsync("Show in navigation");

            // Rename: Unsaved changes beside the status, the tooltip follows the name
            await nameBox.FillAsync(name + " renamed");
            await nameBox.PressAsync("Tab");
            await Assertions.Expect(page.Locator($"{Head} .zauber-unsaved-status")).ToHaveTextAsync("Unsaved changes");
            await Assertions.Expect(page.Locator($"{Head} .zauber-ws-name-box")).ToHaveAttributeAsync("title", name + " renamed");

            // Saved as a draft over the published page: "Published, with changes", in the warning tint
            await page.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator(Badge)).ToHaveTextAsync("Published, with changes");
            await Assertions.Expect(page.Locator(Badge)).ToHaveClassAsync(new Regex("rz-badge-warning"));
            await Assertions.Expect(page.Locator($"{Head} .zauber-unsaved-status")).ToHaveCountAsync(0);

            // Published: the stored page has the new name
            await page.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save and publish", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator(Badge)).ToHaveTextAsync("Published");
            var stored = await site.Data.GetPageAsync(created.Id);
            Assert.Equal(name + " renamed", stored!.Name);
            Assert.Null(stored.UnpublishedContent);

            // The views: a select bar (radios), not tabs; Info hides the content type's tabs and the cards
            var views = page.Locator($"{Head} .zauber-viewbar");
            await Assertions.Expect(views).ToHaveAttributeAsync("role", "radiogroup");
            await Assertions.Expect(views).ToHaveAttributeAsync("aria-label", "Workspace view");
            var info = views.GetByRole(AriaRole.Radio, new() { Name = "Info" });
            var content = views.GetByRole(AriaRole.Radio, new() { Name = "Content" });
            await Assertions.Expect(content).ToHaveAttributeAsync("aria-checked", "true");
            await info.ClickAsync();
            await Assertions.Expect(info).ToHaveAttributeAsync("aria-checked", "true");
            await Assertions.Expect(page.Locator($"{Head} .zauber-ws-tabs")).ToHaveCountAsync(0);
            await Assertions.Expect(shown).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".zauber-ws-scroll input[name=Url]")).ToBeVisibleAsync();

            await content.ClickAsync();
            await Assertions.Expect(content).ToHaveAttributeAsync("aria-checked", "true");
            await Assertions.Expect(tabs).ToHaveCountAsync(3);
            await Assertions.Expect(shown).ToHaveCountAsync(1);
            await Assertions.Expect(page.Locator(".zauber-ws-scroll input[name=Url]")).ToBeHiddenAsync();

            // Back: to the parent page
            await back.ClickAsync();
            await AdminPage.WaitForUrlAsync(page, url => url.EndsWith($"/admin/content/updatecontent/{site.Data.LegalId}", StringComparison.Ordinal));
            await Assertions.Expect(page.Locator($"{Head} input.zauber-name-input")).ToHaveValueAsync(parent.Name!);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(created.Id);
        }
    }

    // c02-c (RV-27): an address with no page says so in place, at that address, with Go to Content (a link); no toast
    // and no redirect to the section's start, and the browser's title says it too
    [Fact]
    public async Task Unknown_page_shows_not_found_in_place()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        var address = $"/admin/content/updatecontent/{Guid.NewGuid()}";
        await AdminPage.GotoAsync(page, address);

        await Assertions.Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Content not found", Level = 1 })).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByText(
            "There's no page at this address. It may have been deleted permanently, or the link is out of date.")).ToBeVisibleAsync();
        Assert.EndsWith(address, page.Url, StringComparison.Ordinal);
        Assert.Equal(0, await page.Locator(".rz-notification-item").CountAsync());
        await Assertions.Expect(page).ToHaveTitleAsync(new Regex("^Content not found"));
        // The state alone: no band, no footer
        Assert.Equal(0, await page.Locator(".zauber-ws-head, .zauber-footer-actions").CountAsync());

        await page.GetByRole(AriaRole.Link, new() { Name = "Go to Content" }).ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => url.EndsWith("/admin/content", StringComparison.Ordinal));
        await AdminPage.AssertNoErrorAsync(page);
    }

    // A06, 02d: at 390 the band wraps (Back and the name, then the status, then the views and Actions), the type's icon
    // hides, each of its targets is 44px; the property rows stack, the label above the editor; nothing scrolls sideways
    [Fact]
    public async Task Header_wraps_and_rows_stack_at_390()
    {
        await using var context = await site.NewContextAsync(390, 844);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{site.Data.AboutId}");
        await page.Locator($"{Head} input.zauber-name-input").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);

        await Assertions.Expect(page.Locator($"{Head} .zauber-ws-icon")).ToBeHiddenAsync();
        var back = (await page.Locator($"{Head} .zauber-ws-row > button").First.BoundingBoxAsync())!;
        var name = (await page.Locator($"{Head} input.zauber-name-input").BoundingBoxAsync())!;
        var views = (await page.Locator($"{Head} .zauber-viewbar").BoundingBoxAsync())!;
        var badge = (await page.Locator(Badge).BoundingBoxAsync())!;
        Assert.True(Math.Abs(back.Y - name.Y) < name.Height, "Back and the name share the first line");
        Assert.True(badge.Y >= name.Y + name.Height - 1, "The status is on the line under the name");
        Assert.True(views.Y >= badge.Y + badge.Height - 1, "The views are under the status");
        foreach (var target in await page.Locator($"{Head} .zauber-ws-row button, {Head} .zauber-ws-tabs [role=tab]").AllAsync())
        {
            if (await target.IsVisibleAsync())
            {
                var box = (await target.BoundingBoxAsync())!;
                Assert.True(box.Height >= 44, $"A header target is {box.Height}px high: {await target.GetAttributeAsync("aria-label") ?? await target.InnerTextAsync()}");
            }
        }

        var firstRow = page.Locator(".zauber-ws-scroll [role=tabpanel]:visible .zauber-prop").First;
        var label = (await firstRow.Locator(".zauber-prop-label").BoundingBoxAsync())!;
        var editor = (await firstRow.Locator(".zauber-prop-editor").BoundingBoxAsync())!;
        Assert.True(editor.Y >= label.Y + label.Height - 1, "The label is above the editor");
        Assert.Equal(label.X, editor.X, 1);
        Assert.False(await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > window.innerWidth"),
            "The page scrolls sideways at 390");
        await AdminPage.AssertNoErrorAsync(page);
    }
}
