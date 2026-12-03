using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Parameters;

namespace ZauberCMS.Admin.E2E.Media;

/// <summary>
/// What the after-P6 comparison with the approved mock-ups found (lane p6f, `pairs-p6`), each measured in the browser:
/// ZA-1276 the media card's picture at 4:3 whatever the image's shape; ZA-1277 the folder's band and toolbar (s07-a,
/// s07-f, s07-h); ZA-1278 the media item (g05-b, g05-f, k07-b, the footer's current crumb); ZA-1279 the upload, Create
/// folder, Move and picker panels (g06-b, g06-c, g06-d, g07-b, e05-b, e05-d, e05-g). In folders of the test's own.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class MediaMockupPairsTests(AdminSite site)
{
    private static async Task<IPage> OpenAsync(IBrowserContext context, string path, string ready)
    {
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, path);
        await page.Locator(ready).First.WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
        return page;
    }

    private static Task<double> NumberAsync(ILocator locator, string script) => locator.EvaluateAsync<double>(script);

    [Fact]
    public async Task ZA1276_a_card_s_picture_is_4_by_3_whatever_the_image_s_shape()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Shapes {data.Tag}");
        await data.ImageAsync($"wide-{data.Tag}.png", folder.Id, 800, 600);
        var square = await data.ImageAsync($"square-{data.Tag}.png", folder.Id, 800, 800);
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await OpenAsync(context, $"/admin/media/folder/{folder.Id}", ".zauber-media-grid .zauber-mcard img");
        await page.WaitForFunctionAsync("() => [...document.querySelectorAll('.zauber-mcard img')].every(i => i.complete)");

        var picture = page.Locator($"[data-zauber-media-item=\"{square.Id:D}\"] .zauber-mcard-img");
        var ratio = await NumberAsync(picture, "e => e.getBoundingClientRect().width / e.getBoundingClientRect().height");
        Assert.InRange(ratio, 1.32, 1.35);
        var heights = await page.Locator(".zauber-media-grid .zauber-mcard").EvaluateAllAsync<double[]>(
            "cards => cards.map(c => Math.round(c.getBoundingClientRect().height))");
        Assert.Single(heights.Distinct());
    }

    [Fact]
    public async Task ZA1277_the_folder_band_and_toolbar_are_as_s07_draws_them()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Band {data.Tag}");
        await data.ImageAsync($"one-{data.Tag}.png", folder.Id);
        await using (var context = await site.NewContextAsync(width: 1440, height: 900))
        {
            var page = await OpenAsync(context, $"/admin/media/folder/{folder.Id}", ".zauber-media-grid .zauber-mcard");
            // Filter by name 320px wide (s07-a)
            Assert.Equal(320, await NumberAsync(page.Locator(".zauber-media-toolbar .zauber-list-search"), "e => Math.round(e.getBoundingClientRect().width)"));
            // Create folder's ▾ is expand_more, as every s07 page draws it
            Assert.Equal("expand_more", (await page.Locator(".zauber-ws-actions .rz-splitbutton-menubutton .rzi").InnerTextAsync()).Trim());
            // The order's menu shows its seven orders whole (s07-h): nothing to scroll
            await page.Locator(".zauber-media-sort").ClickAsync();
            var items = page.Locator(".rz-dropdown-panel .rz-dropdown-item");
            await Assertions.Expect(items).ToHaveCountAsync(7);
            Assert.True(await page.Locator(".rz-dropdown-panel").EvaluateAsync<bool>(
                "p => [...p.querySelectorAll('.rz-dropdown-item')].every(i => { const r = i.getBoundingClientRect(), b = p.getBoundingClientRect(); return r.top >= b.top - 1 && r.bottom <= b.bottom + 1; })"),
                "The order's menu cuts off some of its seven orders");
        }

        // At 390 (s07-f): Create folder ▾ wraps under Actions and Edit, its ▾ a 44px target, and nothing runs off the page
        await using (var narrow = await site.NewContextAsync(width: 390, height: 844))
        {
            var page = await OpenAsync(narrow, $"/admin/media/folder/{folder.Id}", ".zauber-media-grid .zauber-mcard");
            var toggle = page.Locator(".zauber-ws-actions .rz-splitbutton-menubutton");
            Assert.True(await NumberAsync(toggle, "e => e.getBoundingClientRect().width") >= 44);
            Assert.True(await NumberAsync(toggle, "e => e.getBoundingClientRect().right") <= 390 - 4, "Create folder ▾ runs to the edge");
            Assert.True(await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= 390"));
        }
    }

    [Fact]
    public async Task ZA1278_the_media_item_is_as_g05_and_k07_draw_it()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Item {data.Tag}");
        var image = await data.ImageAsync($"sash-{data.Tag}.png", folder.Id);
        var pdf = await data.PdfAsync($"old-plan-{data.Tag}.pdf", folder.Id);
        await site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IMediaService>()
            .DeleteMediaAsync(new DeleteMediaParameters { MediaId = pdf.Id, MoveToRecycleBin = true }));
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await OpenAsync(context, $"/admin/media/updatemedia/{image.Id}", "[data-zauber-media-details]");

        // The footer's current crumb is the page's (aria-current; the theme draws it in the title colour, weight 500)
        var current = page.Locator(".zauber-ws > .zauber-footer-actions .rz-breadcrumb .rz-label").Last;
        await Assertions.Expect(current).ToHaveAttributeAsync("aria-current", "page");
        Assert.Equal("500", await current.EvaluateAsync<string>("e => getComputedStyle(e).fontWeight"));

        // Referenced by: a step (8px) above its first line, as a card body (g05-b, g05-e)
        await page.Locator(".zauber-ws-head .zauber-viewbar").GetByRole(AriaRole.Radio, new() { Name = "Info" }).ClickAsync();
        var references = page.Locator("[data-zauber-info-card=\"references\"] .zauber-mref-body");
        await references.WaitForAsync();
        Assert.Equal(8, await NumberAsync(references, "e => parseFloat(getComputedStyle(e).paddingTop)"));

        // g05-f: the single-file drop zone, its padding a step more and its icon the drop zones' 28px
        await page.Locator(".zauber-ws-head .zauber-viewbar").GetByRole(AriaRole.Radio, new() { Name = "Details" }).ClickAsync();
        await page.Locator("[data-zauber-media-details]").GetByRole(AriaRole.Button, new() { Name = "Remove image" }).ClickAsync();
        var zone = page.Locator(".zauber-mfile-drop");
        await zone.WaitForAsync();
        Assert.Equal(24, await NumberAsync(zone, "e => parseFloat(getComputedStyle(e).paddingTop)"));
        Assert.Equal(28, await NumberAsync(zone.Locator(".zauber-mfile-drop-icon"), "e => parseFloat(getComputedStyle(e).fontSize)"));

        // k07-b: in a binned item's Info the notice is one step (20px) over the two columns
        var binned = await OpenAsync(context, $"/admin/media/updatemedia/{pdf.Id}", ".zauber-recycled-notice");
        await binned.Locator(".zauber-ws-head .zauber-viewbar").GetByRole(AriaRole.Radio, new() { Name = "Info" }).ClickAsync();
        await binned.Locator(".zauber-info-grid").WaitForAsync();
        var gap = await binned.EvaluateAsync<double>(
            "() => document.querySelector('.zauber-info-grid').getBoundingClientRect().top - document.querySelector('.zauber-recycled-notice').getBoundingClientRect().bottom");
        Assert.InRange(gap, 19, 21);
    }

    [Fact]
    public async Task ZA1279_the_upload_create_move_and_picker_panels_are_as_drawn()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Panels {data.Tag}");
        var inner = await data.FolderAsync($"Inner {data.Tag}", folder.Id);
        var image = await data.ImageAsync($"move-{data.Tag}.png", folder.Id);
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await OpenAsync(context, $"/admin/media/folder/{folder.Id}", ".zauber-media-grid .zauber-mcard");

        // Create folder refused: its summary a step (20px) above the card (guide §6.6, g06-b)
        await page.Locator(".zauber-ws-actions .rz-splitbutton").GetByRole(AriaRole.Button, new() { Name = "Create folder" }).ClickAsync();
        var panel = await SidebarTree.PanelAsync(page);
        await Assertions.Expect(panel.GetByRole(AriaRole.Textbox, new() { Name = "Name" })).ToBeFocusedAsync();
        await panel.Locator(".zauber-footer-actions").Last.GetByRole(AriaRole.Button, new() { Name = "Create folder" }).ClickAsync();
        var summary = panel.Locator(".zauber-form-errors");
        await summary.WaitForAsync();
        Assert.Equal(20, await NumberAsync(summary, "e => parseFloat(getComputedStyle(e).marginBottom)"));
        await panel.Locator(".bm-close").ClickAsync();
        await page.Locator("[data-zauber-panel]").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });

        // Upload media (g06-c): the zone 160px high in all, a refused file's notice 12px under its card, the panel's own
        // focus drawn as no ring (g06-d)
        await page.Locator(".zauber-ws-actions .rz-splitbutton").GetByRole(AriaRole.Button, new() { Name = "More create options" }).ClickAsync();
        await page.Locator(".rz-splitbutton-menu").GetByText("Upload media…").ClickAsync();
        panel = await SidebarTree.PanelAsync(page);
        Assert.Equal(160, await NumberAsync(panel.Locator(".zauber-upload-drop"), "e => Math.round(e.getBoundingClientRect().height)"));
        Assert.Equal("none", await panel.EvaluateAsync<string>("e => { e.focus(); return getComputedStyle(e).outlineStyle; }"));
        await panel.Locator("input[type=file]").SetInputFilesAsync(new FilePayload
            { Name = $"scan-{data.Tag}.heic", MimeType = "image/heic", Buffer = "not an image"u8.ToArray() });
        var refused = panel.Locator(".zauber-upload-refused");
        await refused.WaitForAsync();
        var step = await page.EvaluateAsync<double>(
            "() => { const p = document.querySelector('[data-zauber-panel] .zauber-upload-refused'); const z = p.previousElementSibling; return p.getBoundingClientRect().top - z.getBoundingClientRect().bottom; }");
        Assert.InRange(step, 11, 13);
        await SidebarTree.ClosePanelAsync(page);

        // Move an image (g07-b): files greyed with their pictures faded; The top level chosen has the accent bar
        await page.Locator($"a[data-zauber-media-item=\"{image.Id:D}\"]").ClickAsync();
        await page.Locator("[data-zauber-media-details]").WaitForAsync();
        await page.Locator("[data-zauber-actions]").ClickAsync();
        await page.Locator(".rz-context-menu .rz-navigation-item-text").GetByText("Move…", new() { Exact = true }).ClickAsync();
        panel = await SidebarTree.PanelAsync(page);
        var top = panel.Locator(".zauber-place-top");
        await top.ClickAsync();
        await Assertions.Expect(top).ToHaveAttributeAsync("aria-pressed", "true");
        Assert.Equal(3, await NumberAsync(top, "e => parseFloat(getComputedStyle(e, '::before').width)"));
        var row = panel.Locator(".rz-treenode-content").Filter(new() { HasText = $"Panels {data.Tag}" }).First;
        await row.WaitForAsync();
        var thumb = panel.Locator(".rz-treenode-content:has([data-zauber-tree-off]) .zauber-tree-thumb").First;
        if (await thumb.CountAsync() == 0)
        {
            await row.Locator(".rz-tree-toggler").ClickAsync();
        }

        await thumb.WaitForAsync();
        Assert.Equal(0.45, await NumberAsync(thumb, "e => parseFloat(getComputedStyle(e).opacity)"), 2);
        await SidebarTree.ClosePanelAsync(page);
        Assert.NotNull(inner);
    }

    [Fact]
    public async Task ZA1279_the_picker_s_path_and_its_search_at_390_are_as_drawn()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Path {data.Tag}");
        await data.FolderAsync($"Inner {data.Tag}", folder.Id);
        var made = await Workspace.EditorTestPage.CreateAsync(site, "Path picks",
            new Workspace.EditorTestProperty("Gallery", "gallery", new ZauberCMS.Components.Editors.MediaPickerProperty(),
                System.Text.Json.JsonSerializer.Serialize(new ZauberCMS.Components.Editors.Models.MediaPickerSettings { MaxAllowed = 3 })));
        await using var context = await site.NewContextAsync(width: 390, height: 844);
        try
        {
            var page = await OpenAsync(context, made.EditorUrl, "input.zauber-name-field");
            await page.Locator("[role=group][aria-label=\"Gallery\"]").First.GetByRole(AriaRole.Button, new() { Name = "Add media" }).ClickAsync();
            var panel = await SidebarTree.PanelAsync(page);
            await panel.Locator($"[data-zauber-media-item=\"{folder.Id:D}\"]").ClickAsync();
            await panel.Locator(".zauber-media-path [aria-current]").Filter(new() { HasText = $"Path {data.Tag}" }).WaitForAsync();
            // A step either side of the path's slash (e05-b)
            Assert.Equal(8, await NumberAsync(panel.Locator(".zauber-media-path li + li").First,
                "e => parseFloat(getComputedStyle(e, '::before').marginInlineEnd)"));
            // The search a 44px target at 390 (e05-g)
            Assert.True(await NumberAsync(panel.Locator(".zauber-picker-search > .rz-textbox"), "e => e.getBoundingClientRect().height") >= 44);

            // The Upload tab while files upload: Select folder takes no other folder, and says why (guide §2.1)
            await panel.GetByRole(AriaRole.Tab, new() { Name = "Upload" }).ClickAsync();
            using (FailableMediaService.HoldSavesInto(folder.Id))
            {
                await panel.Locator("input[type=file]").SetInputFilesAsync(new FilePayload
                    { Name = $"held-{data.Tag}.png", MimeType = "image/png", Buffer = MediaTestData.PngBytes() });
                var select = panel.GetByRole(AriaRole.Button, new() { Name = "Select folder" });
                await Assertions.Expect(select).ToHaveAttributeAsync("aria-disabled", "true");
                await Assertions.Expect(select).ToHaveAttributeAsync("title", "Files are uploading: wait until they're done");
            }

            // Done: the Media tab shows the folder with the new file chosen (Umbraco's picker after an upload)
            await Assertions.Expect(panel.Locator(".zauber-mcard[aria-pressed=true]")).ToHaveCountAsync(1);
        }
        finally
        {
            await made.RemoveAsync();
        }
    }
}
