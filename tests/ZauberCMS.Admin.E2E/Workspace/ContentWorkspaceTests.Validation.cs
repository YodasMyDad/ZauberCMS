using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// The content workspace (UI redesign P3). This part: a save refused for field problems (R3.8; UI-UX guide §6.7, §7.3;
/// mock-ups 03-workspace-content-validation, blocklist/bl-27): the summary over the cards with one title per action,
/// each problem its field's label as a link to the field (its tab shown first), then its message; the focus on the
/// first field in error; the field's message, its tab's count and its aria-invalid; no toast. It adds pages of its own
/// (under Legal), so it runs with the tree tests that do (TreeDataChangesCollection, declared with the primary
/// constructor in ContentWorkspaceHeaderTests.cs).
/// </summary>
public partial class ContentWorkspaceTests
{
    private const string Summary = ".zauber-ws .zauber-form-errors";
    private const string Toasts = ".zauber-toasts .zauber-toast";

    [Fact]
    public async Task Required_field_blocks_publish_and_summary_link_focuses_field()
    {
        const string name = "Validation publish";
        var created = await site.Data.CreatePageAsync(name, site.Data.LegalId, published: false);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenAsync(context, created.Id);

            // ZA-900: the summary with nothing to say takes no room: the card is the canvas's inset (space-6) below its top
            var scroll = (await page.Locator(".zauber-ws-scroll").BoundingBoxAsync())!;
            var card = page.Locator(".zauber-ws-scroll [role=tabpanel]:visible .zauber-tabcard");
            Assert.Equal(24, (await card.BoundingBoxAsync())!.Y - scroll.Y, 0.5);

            // The required Heading emptied, and another tab shown when Save and publish is pressed
            await Heading(page).FillAsync(string.Empty);
            await Heading(page).PressAsync("Tab");
            await page.GetByRole(AriaRole.Tab, new() { Name = "SEO" }).ClickAsync();
            await page.Locator(PublishButton).ClickAsync();

            // Refused: the button is itself again, nothing is published, and no toast says so (guide §6.7)
            await Assertions.Expect(page.Locator(Summary)).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator(PublishButton)).ToHaveAccessibleNameAsync("Save and publish");
            await Assertions.Expect(page.Locator(Summary)).ToHaveAttributeAsync("role", "alert");
            await Assertions.Expect(page.Locator($"{Summary} .zauber-form-errors-fields"))
                .ToHaveTextAsync("Fix 1 problem before publishing");
            await Assertions.Expect(page.Locator($"{Summary} li")).ToHaveTextAsync(["Heading: Heading is required"]);

            // Over the cards at the canvas's inset, a step (space-5) above the card (03)
            var summaryBox = (await page.Locator(Summary).BoundingBoxAsync())!;
            Assert.Equal(24, summaryBox.Y - scroll.Y, 0.5);
            Assert.Equal(20, (await card.BoundingBoxAsync())!.Y - (summaryBox.Y + summaryBox.Height), 0.5);

            // The focus on the field in error, its tab shown and counted; the field marked and described by its message
            var contentTab = page.GetByRole(AriaRole.Tab, new() { Name = "Content" });
            await Assertions.Expect(contentTab).ToHaveAttributeAsync("aria-selected", "true");
            await Assertions.Expect(contentTab.Locator(".zauber-field-error-count")).ToHaveTextAsync("1");
            await Assertions.Expect(Heading(page)).ToBeFocusedAsync();
            await Assertions.Expect(Heading(page)).ToHaveAttributeAsync("aria-invalid", "true");
            var message = page.Locator(".zauber-ws-scroll [role=tabpanel]:visible .zauber-field-message").First;
            await Assertions.Expect(message).ToContainTextAsync("Heading is required");
            Assert.False((await site.Data.GetPageAsync(created.Id))!.Published);
            await page.WaitForTimeoutAsync(600);
            Assert.Equal(0, await page.Locator(Toasts).CountAsync());

            // With another tab shown the item says where its field is; its link shows that tab and focuses the field
            await page.GetByRole(AriaRole.Tab, new() { Name = "SEO" }).ClickAsync();
            var link = page.Locator($"{Summary} li a");
            await Assertions.Expect(link).ToHaveTextAsync("Content › Heading");
            await link.ClickAsync();
            await Assertions.Expect(contentTab).ToHaveAttributeAsync("aria-selected", "true");
            await Assertions.Expect(Heading(page)).ToBeFocusedAsync();
            await Assertions.Expect(link).ToHaveTextAsync("Heading");

            // By the keyboard too: Enter on the link
            await page.GetByRole(AriaRole.Tab, new() { Name = "Settings" }).ClickAsync();
            await link.FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(Heading(page)).ToBeFocusedAsync();

            // Fixing the field clears its message, the summary and the count, once the value is in (the field left)
            await Heading(page).FillAsync("A heading at last");
            await Heading(page).PressAsync("Tab");
            await Assertions.Expect(page.Locator(Summary)).ToHaveCountAsync(0);
            await Assertions.Expect(contentTab.Locator(".zauber-field-error-count")).ToHaveCountAsync(0);
            await Assertions.Expect(Heading(page)).Not.ToHaveAttributeAsync("aria-invalid", "true");

            await page.Locator(PublishButton).ClickAsync();
            await Assertions.Expect(page.Locator(PublishButton)).ToHaveAccessibleNameAsync("Published");
            Assert.True((await site.Data.GetPageAsync(created.Id))!.Published);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(created.Id);
        }
    }

    // RV-37 (bl-27): a refused Save says "… before this page can be saved", not "… before publishing"; nothing is saved
    [Fact]
    public async Task Refused_save_summary_says_saved()
    {
        const string name = "Validation save";
        var created = await site.Data.CreatePageAsync(name, site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenAsync(context, created.Id);
            await Heading(page).FillAsync(string.Empty);
            await page.Locator(SaveButton).ClickAsync();

            await Assertions.Expect(page.Locator($"{Summary} .zauber-form-errors-fields"))
                .ToHaveTextAsync("Fix 1 problem before this page can be saved");
            await Assertions.Expect(page.Locator($"{Summary} li")).ToHaveTextAsync(["Heading: Heading is required"]);
            await Assertions.Expect(page.Locator(SaveButton)).ToHaveAccessibleNameAsync("Save");
            await Assertions.Expect(Heading(page)).ToBeFocusedAsync();
            var stored = await site.Data.GetPageAsync(created.Id);
            Assert.Null(stored!.UnpublishedContent);
            Assert.Equal(name, Value(stored, "heading"));
            await page.WaitForTimeoutAsync(600);
            Assert.Equal(0, await page.Locator(Toasts).CountAsync());

            // The name emptied too: two problems, the name's first, as the workspace shows them; Save and publish's title
            var nameBox = page.Locator($"{Head} input.zauber-name-input");
            await nameBox.FillAsync(string.Empty);
            await page.Locator(PublishButton).ClickAsync();
            await Assertions.Expect(page.Locator($"{Summary} .zauber-form-errors-fields"))
                .ToHaveTextAsync("Fix 2 problems before publishing");
            var items = page.Locator($"{Summary} li");
            await Assertions.Expect(items).ToHaveCountAsync(2);
            await Assertions.Expect(items.First.Locator("a")).ToHaveTextAsync("Name");
            await Assertions.Expect(items.Nth(1).Locator("a")).ToHaveTextAsync("Heading");
            await Assertions.Expect(nameBox).ToBeFocusedAsync();
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(created.Id);
        }
    }
}
