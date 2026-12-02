using System.Text.Json;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Admin.E2E.Workspace;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Models;

namespace ZauberCMS.Admin.E2E.Media;

/// <summary>
/// The media picker panel like Umbraco's (UI redesign R6.6; guide §7.6; RV-41; mock-ups editors/e05-b, e05-e search,
/// e05-f at the maximum): a grid of cards where a folder opens and a file is chosen, the search across every folder,
/// choices up to the property's maximum and Choose writing them. On a page of the test's own type, with media of its
/// own, all removed when it is done.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class MediaPickerTests(AdminSite site)
{
    private static ILocator Group(IPage page, string property) =>
        page.Locator($"[role=group][aria-label=\"{property}\"]").First;

    private static ILocator Card(ILocator panel, Guid id) => panel.Locator($"[data-zauber-media-item=\"{id:D}\"]");

    private static ILocator Footer(ILocator panel) => panel.Locator(".zauber-footer-actions").Last;

    private static string Settings(int max) => JsonSerializer.Serialize(new MediaPickerSettings { MaxAllowed = max });

    private async Task WithGalleryAsync(int max, Func<IPage, EditorTestPage, Task> check)
    {
        var made = await EditorTestPage.CreateAsync(site, "Media picker",
            new EditorTestProperty("Gallery", "gallery", new MediaPickerProperty(), Settings(max)));
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        try
        {
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, made.EditorUrl);
            await page.Locator("input.zauber-name-field").WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
            await check(page, made);
        }
        finally
        {
            await made.RemoveAsync();
        }
    }

    [Fact]
    public async Task Search_and_choose_two_adds_both()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Picker {data.Tag}");
        var first = await data.ImageAsync($"lantern-{data.Tag}.png", folder.Id);
        var second = await data.ImageAsync($"lighthouse-{data.Tag}.png", folder.Id);
        var other = await data.PdfAsync($"brief-{data.Tag}.pdf", folder.Id);

        await WithGalleryAsync(6, async (page, made) =>
        {
            await Group(page, "Gallery").GetByRole(AriaRole.Button, new() { Name = "Add media" }).ClickAsync();
            var panel = await SidebarTree.PanelAsync(page);
            await Assertions.Expect(panel.Locator(".zauber-panel-head")).ToContainTextAsync("For Gallery · up to 6");

            // The top level: the folder's card opens it, the path says where
            await Card(panel, folder.Id).ClickAsync();
            await Assertions.Expect(panel.Locator(".zauber-media-path [aria-current]")).ToHaveTextAsync($"Picker {data.Tag}");
            await Assertions.Expect(panel.Locator(".zauber-media-grid > li")).ToHaveCountAsync(3);

            // The search spans every folder and hides the path; the match is in bold
            var search = panel.GetByRole(AriaRole.Searchbox, new() { Name = "Search media" });
            await search.FillAsync($"lighthouse-{data.Tag}");
            await Assertions.Expect(panel.Locator(".zauber-media-path")).ToHaveCountAsync(0);
            await Assertions.Expect(panel.Locator(".zauber-picker-status")).ToContainTextAsync("One item matches.");
            await Assertions.Expect(Card(panel, second.Id).Locator("mark")).ToHaveTextAsync($"lighthouse-{data.Tag}");
            await Card(panel, second.Id).ClickAsync();
            await Assertions.Expect(Card(panel, second.Id)).ToHaveAttributeAsync("aria-pressed", "true");

            // The search cleared, the folder shows again with its path: the first chosen too, in the order chosen
            await search.FillAsync(string.Empty);
            await Assertions.Expect(panel.Locator(".zauber-media-path [aria-current]")).ToHaveTextAsync($"Picker {data.Tag}");
            await Card(panel, first.Id).ClickAsync();
            await Assertions.Expect(Card(panel, first.Id)).ToHaveAttributeAsync("aria-pressed", "true");
            await Assertions.Expect(Card(panel, other.Id)).ToHaveAttributeAsync("aria-pressed", "false");
            await Assertions.Expect(panel.Locator(".zauber-picker-count")).ToHaveTextAsync("2 of 6 chosen");

            await Footer(panel).GetByRole(AriaRole.Button, new() { Name = "Choose" }).ClickAsync();
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
            await Assertions.Expect(Group(page, "Gallery").Locator(".zauber-picked-name"))
                .ToHaveTextAsync([second.Name!, first.Name!]);

            // Opened again, the picks are chosen; Cancel changes nothing
            await Group(page, "Gallery").GetByRole(AriaRole.Button, new() { Name = "Add media" }).ClickAsync();
            panel = await SidebarTree.PanelAsync(page);
            await Assertions.Expect(panel.Locator(".zauber-picker-count")).ToHaveTextAsync("2 of 6 chosen");
            await Footer(panel).GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();
            await Assertions.Expect(Group(page, "Gallery").Locator(".zauber-picked-name")).ToHaveCountAsync(2);
            await AdminPage.AssertNoErrorAsync(page);
        });
    }

    [Fact]
    public async Task Max_reached_greys_out_the_rest()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Full {data.Tag}");
        var a = await data.ImageAsync($"a-{data.Tag}.png", folder.Id);
        var b = await data.ImageAsync($"b-{data.Tag}.png", folder.Id);
        var c = await data.ImageAsync($"c-{data.Tag}.png", folder.Id);

        await WithGalleryAsync(2, async (page, _) =>
        {
            await Group(page, "Gallery").GetByRole(AriaRole.Button, new() { Name = "Add media" }).ClickAsync();
            var panel = await SidebarTree.PanelAsync(page);
            await Card(panel, folder.Id).ClickAsync();
            await Card(panel, a.Id).ClickAsync();
            await Card(panel, b.Id).ClickAsync();

            // At the maximum the files not chosen are greyed out and the line says why (e05-f); the folders still open
            await Assertions.Expect(panel.Locator(".zauber-picker-count")).ToHaveTextAsync("2 of 2 chosen");
            await Assertions.Expect(Card(panel, c.Id)).ToHaveAttributeAsync("aria-disabled", "true");
            await Assertions.Expect(panel.Locator(".zauber-picker-status"))
                .ToContainTextAsync("You can pick up to 2 items: remove one to pick another.");
            await Card(panel, c.Id).ClickAsync(new LocatorClickOptions { Force = true });
            await Assertions.Expect(Card(panel, c.Id)).ToHaveAttributeAsync("aria-pressed", "false");

            // One unchosen: the rest can be chosen again
            await Card(panel, a.Id).ClickAsync();
            await Assertions.Expect(Card(panel, c.Id)).Not.ToHaveAttributeAsync("aria-disabled", "true");
            await Card(panel, c.Id).ClickAsync();
            await Footer(panel).GetByRole(AriaRole.Button, new() { Name = "Choose" }).ClickAsync();
            await Assertions.Expect(Group(page, "Gallery").Locator(".zauber-picked-name")).ToHaveTextAsync([b.Name!, c.Name!]);
            await AdminPage.AssertNoErrorAsync(page);
        });
    }
}
