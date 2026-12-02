using System.Text;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Admin.E2E.Workspace;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Models;

namespace ZauberCMS.Admin.E2E.Media;

/// <summary>
/// The P6 screens with axe (WCAG 2.2 AA, guide §9, §14.2) in both themes and at 390, and their keyboard routes: the
/// folder view (grid, table, the refused list, empty), the Create folder, Upload media and Move panels, and the media
/// picker (its grid, at the maximum, its Upload tab). The keyboard: the folder's toolbar and cards in order, a card's
/// link opened with Enter; the picker's cards chosen with Space and Choose pressed with Enter.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class MediaAccessibilityTests(AdminSite site)
{
    private static void AssertNone(List<AxeViolation> violations, string where) =>
        Assert.True(violations.Count == 0, where + ": " + string.Join(Environment.NewLine, violations.Select(v =>
            $"{v.Rule} ({v.Impact}): {v.Help} " + string.Join(" | ", v.Nodes.Select(n => $"{n.Target} {n.Html}")))));

    private static async Task<IPage> OpenFolderAsync(IBrowserContext context, Guid folderId)
    {
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, $"/admin/media/folder/{folderId}");
        await page.Locator(".zauber-media-toolbar").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
        return page;
    }

    [Theory]
    [InlineData(false, 1440)]
    [InlineData(true, 1440)]
    [InlineData(false, 390)]
    public async Task The_folder_view_and_its_panels_have_no_axe_violation(bool dark, int width)
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Axe {data.Tag}");
        var empty = await data.FolderAsync($"Empty {data.Tag}", folder.Id);
        await data.ImageAsync("sash-window.png", folder.Id);
        await data.PdfAsync("planning-statement.pdf", folder.Id);

        await using var context = await site.NewContextAsync(width: width, height: 900, dark: dark);
        var page = await OpenFolderAsync(context, folder.Id);
        await Assertions.Expect(page.Locator(".zauber-media-grid .zauber-mcard")).ToHaveCountAsync(3);
        AssertNone(await AxeReport.RunAsync(page), "grid");

        // The refused list after a drop of a type the site doesn't take (s07-d)
        await MediaTestData.DropFilesAsync(page, page.Locator(".zauber-media-canvas"),
            ("scan.heic", "image/heic", Encoding.ASCII.GetBytes("not an image")));
        await page.Locator(".zauber-upload-refused").WaitForAsync();
        AssertNone(await AxeReport.RunAsync(page), "refused list");

        await page.Locator(".zauber-media-views").GetByRole(AriaRole.Radio, new() { Name = "Table" }).ClickAsync();
        await page.Locator(".zauber-media-table").WaitForAsync();
        AssertNone(await AxeReport.RunAsync(page), "table");

        // Create folder (g06-a) and its refusal (g06-b), then the upload panel (g06-c)
        await page.Locator(".zauber-ws-actions .rz-splitbutton").GetByRole(AriaRole.Button, new() { Name = "Create folder" }).ClickAsync();
        var panel = await SidebarTree.PanelAsync(page);
        await panel.Locator(".zauber-footer-actions").Last.GetByRole(AriaRole.Button, new() { Name = "Create folder" }).ClickAsync();
        await Assertions.Expect(panel.GetByRole(AriaRole.Textbox, new() { Name = "Name" })).ToHaveAttributeAsync("aria-invalid", "true");
        AssertNone(await AxeReport.RunAsync(page), "create folder");
        await panel.GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();
        await page.Locator("[data-zauber-panel]").WaitForAsync(new() { State = WaitForSelectorState.Detached });

        await page.Locator(".zauber-ws-actions .rz-splitbutton").GetByRole(AriaRole.Button, new() { Name = "More create options" }).ClickAsync();
        await page.Locator(".rz-splitbutton-menu").GetByText("Upload media…").ClickAsync();
        panel = await SidebarTree.PanelAsync(page);
        await panel.Locator(".zauber-upload-drop").WaitForAsync();
        AssertNone(await AxeReport.RunAsync(page), "upload panel");
        await SidebarTree.ClosePanelAsync(page);

        // Move (g07-a), from the folder's Actions
        await page.Locator("[data-zauber-actions]").ClickAsync();
        await page.Locator(".rz-context-menu .rz-navigation-item-text").GetByText("Move…", new() { Exact = true }).ClickAsync();
        panel = await SidebarTree.PanelAsync(page);
        await panel.Locator(".zauber-place-pick .rz-treenode-content").First.WaitForAsync();
        AssertNone(await AxeReport.RunAsync(page), "move panel");
        await panel.GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();
        await page.Locator("[data-zauber-panel]").WaitForAsync(new() { State = WaitForSelectorState.Detached });

        // An empty folder (s10-a)
        await AdminPage.GotoAsync(page, $"/admin/media/folder/{empty.Id}");
        await page.Locator(".zauber-empty").WaitForAsync();
        AssertNone(await AxeReport.RunAsync(page), "empty folder");
    }

    [Theory]
    [InlineData(false, 1440)]
    [InlineData(true, 1440)]
    [InlineData(false, 390)]
    public async Task The_media_picker_has_no_axe_violation(bool dark, int width)
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Pick axe {data.Tag}");
        var a = await data.ImageAsync("a.png", folder.Id);
        await data.ImageAsync("b.png", folder.Id);
        await data.PdfAsync("c.pdf", folder.Id);
        var made = await EditorTestPage.CreateAsync(site, "Media picker axe",
            new EditorTestProperty("Gallery", "gallery", new MediaPickerProperty(),
                System.Text.Json.JsonSerializer.Serialize(new MediaPickerSettings { MaxAllowed = 1, AllowedMediaTypes = [ZauberCMS.Core.Media.Models.MediaType.Image] })));
        await using var context = await site.NewContextAsync(width: width, height: 900, dark: dark);
        try
        {
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, made.EditorUrl);
            await page.Locator("input.zauber-name-field").WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
            await page.Locator("[role=group][aria-label=\"Gallery\"]").First.GetByRole(AriaRole.Button, new() { Name = "Add media" }).ClickAsync();
            var panel = await SidebarTree.PanelAsync(page);
            await panel.Locator($"[data-zauber-media-item=\"{folder.Id:D}\"]").ClickAsync();
            await panel.Locator($"[data-zauber-media-item=\"{a.Id:D}\"]").ClickAsync();
            // A picker of one, images only: the PDF greyed out with the line (e05-h)
            await Assertions.Expect(panel.Locator(".zauber-mcard.is-off")).ToHaveCountAsync(1);
            AssertNone(await AxeReport.RunAsync(page), "picker grid");

            await panel.GetByRole(AriaRole.Tab, new() { Name = "Upload" }).ClickAsync();
            await panel.Locator(".zauber-upload-drop").WaitForAsync();
            AssertNone(await AxeReport.RunAsync(page), "picker upload tab");
        }
        finally
        {
            // While its browser is still open (ZA-782: a deleted page's editor on a closed browser's circuit logs its
            // navigation's error in another test's window)
            await made.RemoveAsync();
        }
    }

    // Guide §14.2: the folder's controls in the order they are seen, a card's link opened with Enter; the picker's cards
    // chosen with Space and Choose pressed with Enter
    [Fact]
    public async Task The_folder_and_the_picker_work_by_keyboard()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Keys {data.Tag}");
        var inner = await data.FolderAsync($"Inner {data.Tag}", folder.Id);
        var image = await data.ImageAsync($"keys-{data.Tag}.png", folder.Id);
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await OpenFolderAsync(context, folder.Id);

        // Filter → order → Grid | Table → Upload → the first card, each showing the ring
        var filter = page.GetByRole(AriaRole.Textbox, new() { Name = $"Filter Keys {data.Tag} by name" });
        await filter.FocusAsync();
        var order = new List<string>();
        for (var i = 0; i < 6; i++)
        {
            // At a person's pace: Radzen's select bar decides on its server round trip whether a key is its own
            await page.WaitForTimeoutAsync(200);
            await page.Keyboard.PressAsync("Tab");
            order.Add(await page.EvaluateAsync<string>("""
                () => {
                  const e = document.activeElement;
                  const ring = getComputedStyle(e).outlineStyle !== 'none' || getComputedStyle(e).boxShadow !== 'none';
                  return (e.closest('.zauber-media-sort') ? 'sort' : e.closest('.zauber-media-views') ? 'views'
                    : e.closest('.zauber-media-upload') ? 'upload' : e.classList.contains('zauber-mcard') ? 'card' : e.tagName) + (ring ? '' : '!');
                }
                """));
        }

        // In order, each with its ring ("!" marks one without), one Tab each: the view bar no longer holds a Tab (ZA-1165)
        Assert.True(order.Take(4).SequenceEqual(["sort", "views", "upload", "card"]), "The stops: " + string.Join(", ", order));
        // Enter on a folder's card opens it
        await page.Locator($"[data-zauber-media-item=\"{inner.Id:D}\"]").FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await AdminPage.WaitForUrlAsync(page, url => url.Contains(inner.Id.ToString(), StringComparison.OrdinalIgnoreCase));

        // The picker: the folder's card opened with Enter, the image chosen with Space, Choose with Enter
        var made = await EditorTestPage.CreateAsync(site, "Media picker keys",
            new EditorTestProperty("Gallery", "gallery", new MediaPickerProperty(),
                System.Text.Json.JsonSerializer.Serialize(new MediaPickerSettings { MaxAllowed = 3 })));
        try
        {
            await AdminPage.GotoAsync(page, made.EditorUrl);
            await page.Locator("input.zauber-name-field").WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
            await page.Locator("[role=group][aria-label=\"Gallery\"]").First.GetByRole(AriaRole.Button, new() { Name = "Add media" }).ClickAsync();
            var panel = await SidebarTree.PanelAsync(page);
            await panel.Locator($"[data-zauber-media-item=\"{folder.Id:D}\"]").FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            // ZA-1262: the card pressed is gone with the folder it was in; the focus is on the opened folder's first
            // card, never on the page, and the keys carry on from there (nothing is focused by hand)
            var firstCard = panel.Locator(".zauber-media-grid [data-zauber-media-item]").First;
            await Assertions.Expect(firstCard).ToBeFocusedAsync();
            // ZA-1275: a folder's card in the picker is named by what it shows (axe label-content-name-mismatch)
            AssertNone(await AxeReport.RunAsync(page), "picker, a folder with a folder in it");
            var card = panel.Locator($"[data-zauber-media-item=\"{image.Id:D}\"]");
            var imageFirst = await firstCard.GetAttributeAsync("data-zauber-media-item") == image.Id.ToString("D");
            if (!imageFirst)
            {
                await page.Keyboard.PressAsync("Tab");
            }

            await Assertions.Expect(card).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Space");
            await Assertions.Expect(card).ToHaveAttributeAsync("aria-pressed", "true");

            // The path's "Media", the Tab stop before the cards, opens the top level: its first card has the focus
            await page.Keyboard.PressAsync("Shift+Tab");
            if (!imageFirst)
            {
                await page.Keyboard.PressAsync("Shift+Tab");
            }

            await Assertions.Expect(panel.Locator(".zauber-media-path-link")).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(panel.Locator(".zauber-media-path [aria-current]")).ToHaveTextAsync("Media");
            await Assertions.Expect(panel.Locator(".zauber-media-grid [data-zauber-media-item]").First).ToBeFocusedAsync();
            await panel.Locator(".zauber-footer-actions").Last.GetByRole(AriaRole.Button, new() { Name = "Choose" }).FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator("[role=group][aria-label=\"Gallery\"]").First.Locator(".zauber-picked-name"))
                .ToHaveTextAsync([image.Name!]);
        }
        finally
        {
            await made.RemoveAsync();
        }

        await AdminPage.AssertNoErrorAsync(page);
    }
}
