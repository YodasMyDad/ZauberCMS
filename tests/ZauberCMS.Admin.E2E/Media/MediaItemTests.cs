using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Admin.E2E.Workspace;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Shared.Models;
using ContentItem = ZauberCMS.Core.Content.Models.Content;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Admin.E2E.Media;

/// <summary>
/// The media item's workspace (UI redesign R6.3; guide §6.14, §7.8; RV-40; mock-ups media/g05-a…g05-g, k07-a, k07-b):
/// the content workspace's band, one Details card and Info (Links, Referenced by, General), the footer's Save; an item
/// in the recycle bin shown to read with Restore; and R6.4's old Create folder addresses, which open the panel. Each
/// test's media are its own, at the top level, deleted when it is done; tests that make pages run with the others
/// that change the sample data.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class MediaItemTests(AdminSite site)
{
    private static ILocator Toast(IPage page, string title) =>
        page.Locator(".zauber-toasts > .zauber-toast").Filter(new() { HasText = title });

    private static ILocator Footer(IPage page) => page.Locator(".zauber-ws > .zauber-footer-actions");

    private static ILocator Views(IPage page) => page.Locator(".zauber-ws-head .zauber-viewbar");

    private static ILocator References(IPage page) =>
        page.Locator("[data-zauber-info-card=\"references\"] [data-zauber-reference]");

    private static void AssertNone(List<AxeViolation> violations, string where) =>
        Assert.True(violations.Count == 0, where + ": " + string.Join(Environment.NewLine, violations.Select(v =>
            $"{v.Rule} ({v.Impact}): {v.Help} " + string.Join(" | ", v.Nodes.Select(n => $"{n.Target} {n.Html}")))));

    private static async Task<IPage> OpenItemAsync(IBrowserContext context, Guid mediaId)
    {
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, $"/admin/media/updatemedia/{mediaId}");
        await page.Locator(".zauber-ws-head .zauber-name-input").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
        return page;
    }

    // The Actions menu open and its opening animation over (axe reads the colours as they are drawn)
    private static async Task MenuOpenedAsync(IPage page)
    {
        await Assertions.Expect(page.Locator(".rz-context-menu")).ToBeVisibleAsync();
        await page.WaitForFunctionAsync(
            "() => { const p = document.querySelector('.rz-context-menu')?.closest('.rz-popup') ?? document.querySelector('.rz-context-menu'); " +
            "return !!p && !p.getAnimations({ subtree: true }).some(a => a.playState === 'running'); }");
        await page.EvaluateAsync("() => new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)))");
    }

    private static async Task ShowInfoAsync(IPage page)
    {
        await Views(page).GetByRole(AriaRole.Radio, new() { Name = "Info" }).ClickAsync();
        await page.Locator("[data-zauber-info-card=\"general\"]").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
    }

    [Fact]
    public async Task Edit_alt_text_and_see_usage()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Item {data.Tag}");
        var image = await data.ImageAsync("sash-window.png", folder.Id);
        var user = await EditorTestPage.CreateAsync(site, $"Uses the window {data.Tag}",
            new EditorTestProperty("Photo", "photo", new MediaPickerProperty(), Value: JsonSerializer.Serialize(new[] { image.Id })));
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await OpenItemAsync(context, image.Id);

            // The band (g05-a): Back to its folder, the name, Details | Info, Actions; no Create under a file
            await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = $"Back to Item {data.Tag}" })).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator(".zauber-ws-head").GetByRole(AriaRole.Textbox, new() { Name = "Name" }))
                .ToHaveValueAsync("sash-window.png");
            await Assertions.Expect(Views(page).GetByRole(AriaRole.Radio)).ToHaveCountAsync(2);
            await Assertions.Expect(Views(page).GetByRole(AriaRole.Radio, new() { Name = "Details" })).ToHaveAttributeAsync("aria-checked", "true");
            await Assertions.Expect(Views(page).GetByRole(AriaRole.Radio, new() { Name = "Info" })).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator("[data-zauber-actions]")).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator(".zauber-ws-head").GetByRole(AriaRole.Button, new() { Name = "Create" }))
                .ToHaveCountAsync(0);
            // Details: the file's bar over the focal point; Alt text; Requires authentication
            var details = page.Locator("[data-zauber-media-details]");
            await Assertions.Expect(details.Locator(".zauber-cropper-name")).ToHaveTextAsync("sash-window.png");
            await Assertions.Expect(details.GetByRole(AriaRole.Button, new() { Name = "Remove image" })).ToBeVisibleAsync();
            await Assertions.Expect(details.Locator(".zauber-cropper-focal")).ToBeVisibleAsync();
            // The footer: Media, the folder, the item, then Save
            await Assertions.Expect(Footer(page).Locator(".rz-breadcrumb-item")).ToHaveTextAsync(["Media", $"Item {data.Tag}", "sash-window.png"]);

            // Alt text typed and saved with Ctrl S, as the footer's Save does
            var alt = details.GetByRole(AriaRole.Textbox, new() { Name = "Alt text" });
            await alt.FillAsync("Timber sash window");
            await alt.PressAsync("Tab");
            await page.Keyboard.PressAsync("Control+s");
            await Assertions.Expect(Toast(page, "'sash-window.png' saved")).ToHaveCountAsync(1);
            Assert.Equal("Timber sash window", (await data.StoredAsync(image.Id))!.AltTag);

            // Info (g05-b): its link, the page that uses it, and General's facts
            await ShowInfoAsync(page);
            var link = page.Locator("[data-zauber-info-card=\"links\"] a.rz-link");
            await Assertions.Expect(link).ToHaveTextAsync($"/{image.Url}");
            await Assertions.Expect(link).ToHaveAttributeAsync("target", "_blank");
            await Assertions.Expect(References(page)).ToHaveCountAsync(1);
            await Assertions.Expect(References(page).First.GetByRole(AriaRole.Link)).ToHaveTextAsync($"Uses the window {data.Tag}");
            await Assertions.Expect(References(page).First.GetByRole(AriaRole.Link))
                .ToHaveAttributeAsync("href", $"/admin/content/updatecontent/{user.PageId}");
            await Assertions.Expect(References(page).First).ToContainTextAsync("Page");
            var general = page.Locator("[data-zauber-info-card=\"general\"]");
            await Assertions.Expect(general.Locator("[data-zauber-info=\"dimensions\"]")).ToHaveTextAsync("400 × 300 px");
            await Assertions.Expect(general.Locator("[data-zauber-info=\"type\"]")).ToContainTextAsync("Image");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await user.RemoveAsync();
        }
    }

    [Fact]
    public async Task Binned_media_opens_read_only()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Binned {data.Tag}");
        var image = await data.ImageAsync("hero-draft.png", folder.Id);
        await site.Data.AsAdministratorAsync(async sp => await sp.GetRequiredService<IMediaService>()
            .DeleteMediaAsync(new DeleteMediaParameters { MediaId = image.Id, MoveToRecycleBin = true }));
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await OpenItemAsync(context, image.Id);

        // k07-a: Back to Recycle bin, the name to read, the notice with Restore, the focal point shown (not a control),
        // the values as text, nothing to remove and no footer
        await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Back to Recycle bin" })).ToBeVisibleAsync();
        Assert.NotNull(await page.Locator(".zauber-ws-head .zauber-name-input").GetAttributeAsync("readonly"));
        var notice = page.Locator(".zauber-recycled-notice");
        await Assertions.Expect(notice).ToContainTextAsync("This item is in the recycle bin");
        await Assertions.Expect(notice.GetByRole(AriaRole.Button, new() { Name = "Restore" })).ToBeVisibleAsync();
        var details = page.Locator("[data-zauber-media-details]");
        await Assertions.Expect(details.Locator("span.zauber-cropper-focal")).ToBeVisibleAsync();
        await Assertions.Expect(details.Locator("button.zauber-cropper-focal")).ToHaveCountAsync(0);
        await Assertions.Expect(details.GetByRole(AriaRole.Button, new() { Name = "Remove image" })).ToHaveCountAsync(0);
        await Assertions.Expect(details.Locator("div.zauber-ro")).ToHaveTextAsync("Off");
        await Assertions.Expect(Footer(page)).ToHaveCountAsync(0);

        // k07-b: Info puts Status first
        await ShowInfoAsync(page);
        await Assertions.Expect(page.Locator("[data-zauber-info-card=\"general\"] dt").First).ToHaveTextAsync("Status");
        await Assertions.Expect(page.Locator("[data-zauber-info=\"status\"]")).ToHaveTextAsync("In the recycle bin");

        // Restore: the page is the item's again, Save in its footer
        await notice.GetByRole(AriaRole.Button, new() { Name = "Restore" }).ClickAsync();
        await Assertions.Expect(Toast(page, "'hero-draft.png' restored")).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator(".zauber-recycled-notice")).ToHaveCountAsync(0);
        await Assertions.Expect(Footer(page).GetByRole(AriaRole.Button, new() { Name = "Save" })).ToBeVisibleAsync();
        Assert.False((await data.StoredAsync(image.Id))!.Deleted);
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task Remove_image_without_new_file_is_refused()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Refused {data.Tag}");
        var image = await data.ImageAsync("sash-window.png", folder.Id);
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await OpenItemAsync(context, image.Id);

        // Remove image: the single-file drop zone takes the file's place (g05-f), and the focus goes to it
        await page.Locator("[data-zauber-media-details]").GetByRole(AriaRole.Button, new() { Name = "Remove image" }).ClickAsync();
        var choose = page.Locator("[data-zauber-media-details] input[type=file]");
        await Assertions.Expect(choose).ToHaveAttributeAsync("aria-label", "Choose a file");
        await Assertions.Expect(choose).ToBeFocusedAsync();
        await Assertions.Expect(page.Locator(".zauber-mfile-drop")).ToContainTextAsync("or drop it here");

        // Save without a new file: the summary, the zone's danger edge and its message; no toast
        await Footer(page).GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();
        await Assertions.Expect(page.Locator(".zauber-ws-inner")).ToContainTextAsync("One field needs correcting before this can be saved.");
        await Assertions.Expect(choose).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(page.Locator(".zauber-mfile-drop.is-invalid")).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator("[data-zauber-media-details]")).ToContainTextAsync("Choose a file for this item.");
        await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast")).ToHaveCountAsync(0);
        // Nothing was saved: the stored file stays
        Assert.Equal(image.Url, (await data.StoredAsync(image.Id))!.Url);

        // Choosing a file clears the refusal and shows it by name, ready to save. The zone and its input, which had the
        // focus (the field in error), are hidden then: the focus goes to the chosen file's Remove, not to the page (ZA-1269)
        await Assertions.Expect(choose).ToBeFocusedAsync();
        await choose.SetInputFilesAsync(new FilePayload { Name = "new-window.png", MimeType = "image/png", Buffer = MediaTestData.PngBytes() });
        await Assertions.Expect(page.Locator("[data-zauber-media-details] .zauber-mfile-name")).ToHaveTextAsync("new-window.png");
        await Assertions.Expect(page.Locator("[data-zauber-media-details] .zauber-mfile-bar").GetByRole(AriaRole.Button, new() { Name = "Remove image" }))
            .ToBeFocusedAsync();
        // Info and back keeps the chosen file (Details is hidden, not removed), and Info shows the stored item
        await ShowInfoAsync(page);
        await Assertions.Expect(page.Locator("[data-zauber-info-card=\"links\"] a.rz-link")).ToHaveTextAsync($"/{image.Url}");
        await Views(page).GetByRole(AriaRole.Radio, new() { Name = "Details" }).ClickAsync();
        await Assertions.Expect(page.Locator("[data-zauber-media-details] .zauber-mfile-name")).ToHaveTextAsync("new-window.png");
        await Footer(page).GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();
        await Assertions.Expect(Toast(page, "'sash-window.png' saved")).ToHaveCountAsync(1);
        Assert.EndsWith("new-window.png", (await data.StoredAsync(image.Id))!.Url, StringComparison.Ordinal);
        // ZA-1260: the replaced file is gone, so its old address serves nothing
        var old = await context.APIRequest.GetAsync($"{site.BaseUrl}/{image.Url}");
        Assert.Equal(404, old.Status);
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task Svg_info_has_no_dimensions()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Svg {data.Tag}");
        var svg = await SvgAsync(folder.Id, "fenwick-hale-logo.svg");
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await OpenItemAsync(context, svg.Id);

        // g05-d: the bar and the picture; no focal point (an SVG can't be cropped)
        var details = page.Locator("[data-zauber-media-details]");
        await Assertions.Expect(details.Locator(".zauber-mfile-name")).ToHaveTextAsync("fenwick-hale-logo.svg");
        await Assertions.Expect(details.Locator(".zauber-mfile-picture img")).ToHaveAttributeAsync("src", $"/{svg.Url}");
        await Assertions.Expect(details.Locator(".zauber-cropper")).ToHaveCountAsync(0);
        await Assertions.Expect(details).Not.ToContainTextAsync("focal point");

        // Its Info has the type and the size, and no Dimensions (it has none: 0 × 0)
        await ShowInfoAsync(page);
        var general = page.Locator("[data-zauber-info-card=\"general\"]");
        await Assertions.Expect(general.Locator("[data-zauber-info=\"size\"]")).ToBeVisibleAsync();
        await Assertions.Expect(general.Locator("[data-zauber-info=\"dimensions\"]")).ToHaveCountAsync(0);
        await Assertions.Expect(general.Locator("dt")).Not.ToContainTextAsync(["Dimensions"]);
        await Assertions.Expect(page.Locator("[data-zauber-references-none]")).ToHaveTextAsync("No page or member uses this item.");
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task Usage_in_block_names_its_page()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Blocks {data.Tag}");
        var image = await data.ImageAsync("street-front.png", folder.Id);
        var made = await BlockPageAsync(data.Tag, image.Id);
        try
        {
            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await OpenItemAsync(context, image.Id);
            await ShowInfoAsync(page);

            // Two blocks of one page pick it: the page, once, by its own name and link; never a block's
            await Assertions.Expect(References(page)).ToHaveCountAsync(1);
            var row = References(page).First;
            await Assertions.Expect(row.GetByRole(AriaRole.Link)).ToHaveTextAsync(made.PageName);
            await Assertions.Expect(row.GetByRole(AriaRole.Link)).ToHaveAttributeAsync("href", $"/admin/content/updatecontent/{made.PageId}");
            await Assertions.Expect(page.Locator("[data-zauber-info-card=\"references\"]")).Not.ToContainTextAsync("Feature with a photo");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await RemoveBlockPageAsync(made);
        }
    }

    [Fact]
    public async Task Old_create_folder_addresses_open_the_panel()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Address {data.Tag}");
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();

        // R6.4: /createfolder/{parent} opens Create folder over the folder's page, in place of the address
        await AdminPage.GotoAsync(page, $"/admin/media/createfolder/{folder.Id}");
        var panel = await SidebarTree.PanelAsync(page);
        await Assertions.Expect(panel.Locator("h2")).ToHaveTextAsync("Create folder");
        await Assertions.Expect(panel).ToContainTextAsync($"In Address {data.Tag}");
        await AdminPage.WaitForUrlAsync(page, url => url.EndsWith($"/admin/media/folder/{folder.Id}", StringComparison.OrdinalIgnoreCase));
        // It makes the folder there
        await panel.GetByRole(AriaRole.Textbox, new() { Name = "Name" }).FillAsync($"Inner {data.Tag}");
        await panel.GetByRole(AriaRole.Textbox, new() { Name = "Name" }).PressAsync("Enter");
        await Assertions.Expect(Toast(page, $"'Inner {data.Tag}' created")).ToHaveCountAsync(1);
        Assert.Contains(await data.ChildrenAsync(folder.Id), m => m.Name == $"Inner {data.Tag}");

        // /createfolder: at the top level, over the Media start
        await AdminPage.GotoAsync(page, "/admin/media/createfolder");
        panel = await SidebarTree.PanelAsync(page);
        await Assertions.Expect(panel.Locator("h2")).ToHaveTextAsync("Create folder");
        await Assertions.Expect(panel).ToContainTextAsync("At the top level");
        await AdminPage.WaitForUrlAsync(page, url => url.EndsWith("/admin/media", StringComparison.OrdinalIgnoreCase));
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Theory]
    [InlineData(false, 1440)]
    [InlineData(true, 1440)]
    [InlineData(false, 390)]
    public async Task The_item_pages_have_no_axe_violation(bool dark, int width)
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Axe item {data.Tag}");
        var image = await data.ImageAsync("sash-window.png", folder.Id);
        var pdf = await data.PdfAsync("planning-statement.pdf", folder.Id);
        var binned = await data.ImageAsync("hero-draft.png", folder.Id);
        await site.Data.AsAdministratorAsync(async sp => await sp.GetRequiredService<IMediaService>()
            .DeleteMediaAsync(new DeleteMediaParameters { MediaId = binned.Id, MoveToRecycleBin = true }));
        var user = await EditorTestPage.CreateAsync(site, $"Axe user {data.Tag}",
            new EditorTestProperty("Photo", "photo", new MediaPickerProperty(), Value: JsonSerializer.Serialize(new[] { image.Id })));
        try
        {
            await using var context = await site.NewContextAsync(width: width, height: 900, dark: dark);
            var page = await OpenItemAsync(context, image.Id);
            AssertNone(await AxeReport.RunAsync(page), "image");
            await ShowInfoAsync(page);
            await Assertions.Expect(References(page)).ToHaveCountAsync(1);
            AssertNone(await AxeReport.RunAsync(page), "image info");

            // The no-file refusal (g05-f)
            await Views(page).GetByRole(AriaRole.Radio, new() { Name = "Details" }).ClickAsync();
            await page.Locator("[data-zauber-media-details]").GetByRole(AriaRole.Button, new() { Name = "Remove image" }).ClickAsync();
            await Footer(page).GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();
            await Assertions.Expect(page.Locator(".zauber-mfile-drop.is-invalid")).ToHaveCountAsync(1);
            AssertNone(await AxeReport.RunAsync(page), "no file");

            // A file (g05-c) with its Actions open, and a binned item (k07-a, k07-b); leaving asks about the removed
            // image, so the page is a new one
            page = await OpenItemAsync(context, pdf.Id);
            AssertNone(await AxeReport.RunAsync(page), "file");
            await page.Locator("[data-zauber-actions]").ClickAsync();
            await MenuOpenedAsync(page);
            AssertNone(await AxeReport.RunAsync(page), "file actions");
            await page.Keyboard.PressAsync("Escape");

            page = await OpenItemAsync(context, binned.Id);
            AssertNone(await AxeReport.RunAsync(page), "binned");
            await ShowInfoAsync(page);
            AssertNone(await AxeReport.RunAsync(page), "binned info");
        }
        finally
        {
            await user.RemoveAsync();
        }
    }

    [Fact]
    public async Task The_keyboard_reaches_every_part_in_order_and_saves_with_Ctrl_S()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Keys {data.Tag}");
        var pdf = await data.PdfAsync("planning-statement.pdf", folder.Id);
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await OpenItemAsync(context, pdf.Id);

        // Back, then the name; the views by the arrow keys (guide §9): Info, then Details again
        await page.GetByRole(AriaRole.Button, new() { Name = $"Back to Keys {data.Tag}" }).FocusAsync();
        await page.Keyboard.PressAsync("Tab");
        var name = page.Locator(".zauber-ws-head").GetByRole(AriaRole.Textbox, new() { Name = "Name" });
        await Assertions.Expect(name).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(Views(page)).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("ArrowRight");
        await page.Keyboard.PressAsync("Enter");
        await page.Locator("[data-zauber-info-card=\"general\"]").WaitForAsync();
        await page.Keyboard.PressAsync("ArrowLeft");
        await page.Keyboard.PressAsync("Enter");
        await page.Locator("[data-zauber-media-details]").WaitForAsync();

        // From Actions: the card's Remove file and its switch, then the footer's links and Save, in that order
        await page.Locator("[data-zauber-actions]").FocusAsync();
        var order = new List<string>();
        for (var i = 0; i < 6; i++)
        {
            await page.Keyboard.PressAsync("Tab");
            order.Add(await page.EvaluateAsync<string>(
                "() => { const e = document.activeElement; return e.getAttribute('role') === 'switch' ? 'switch' : (e.getAttribute('aria-label') || e.innerText || e.name || e.tagName).trim(); }"));
        }

        // Remove file, then Requires authentication's switch next (ZA-1273: the switch was not checked), then the footer
        Assert.True(order.Take(2).SequenceEqual(["Remove file", "switch"]), string.Join(" | ", order));
        Assert.True(order.IndexOf("Media") > 1 && order.IndexOf("Save") > order.IndexOf("Media"), string.Join(" | ", order));

        // The name changed and saved with Ctrl S, the focus staying in the box
        await name.FillAsync($"Statement {data.Tag}");
        await name.PressAsync("Control+s");
        await Assertions.Expect(Toast(page, $"'Statement {data.Tag}' saved")).ToHaveCountAsync(1);
        await Assertions.Expect(name).ToBeFocusedAsync();
        Assert.Equal($"Statement {data.Tag}", (await data.StoredAsync(pdf.Id))!.Name);
        await AdminPage.AssertNoErrorAsync(page);
    }

    // ---- Data ----

    // An SVG item, stored as the disk provider stores one (media/{id}/name, no width or height), its file written where
    // the site serves it: the default allowed types leave .svg out, so it is not uploaded through the service
    private Task<MediaItem> SvgAsync(Guid folderId, string name) => site.Data.AsAdministratorAsync(async sp =>
    {
        var id = Guid.NewGuid();
        var url = $"media/{id}/{name}";
        var path = Path.Combine(sp.GetRequiredService<IWebHostEnvironment>().WebRootPath, "media", id.ToString(), name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path,
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"120\" height=\"120\" viewBox=\"0 0 120 120\">" +
            "<rect width=\"120\" height=\"120\" rx=\"16\" fill=\"#C8732D\"/></svg>", Encoding.UTF8);
        var folder = await sp.GetRequiredService<IMediaService>().GetMediaAsync(new GetMediaParameters { Id = folderId });
        var item = new MediaItem
        {
            Id = id, Name = name, MediaType = MediaType.Image, Url = url, ParentId = folderId, FileSize = new FileInfo(path).Length,
            Path = [.. folder!.Path, id]
        };
        var db = sp.GetRequiredService<IZauberDbContext>();
        db.Medias.Add(item);
        await db.SaveChangesAsync();
        return item;
    });

    private sealed record BlockPage(Guid PageId, string PageName, Guid PageTypeId, Guid ElementTypeId);

    // A test's own element type with a media picker, a page type with a block list of it, and a page under Legal with
    // two blocks that pick the image
    private async Task<BlockPage> BlockPageAsync(string tag, Guid imageId)
    {
        var content = (Func<IServiceProvider, IContentService>)(sp => sp.GetRequiredService<IContentService>());
        var tab = new Tab { Name = "Content", SortOrder = 1 };
        var tabs = new ContentType().Tabs;
        tabs.Insert(0, tab);
        var photo = new PropertyType
        {
            Name = "Photo", Alias = "photo", Component = typeof(MediaPickerProperty).FullName,
            ComponentAlias = new MediaPickerProperty().Alias, TabId = tab.Id, TabAlias = tab.Alias, SortOrder = 1
        };
        var element = await site.Data.AsAdministratorAsync(async sp => Ok(await content(sp).SaveContentTypeAsync(
            new SaveContentTypeParameters
            {
                ContentType = new ContentType
                {
                    Name = $"Photo block {tag}", Alias = $"photoBlock{tag}", Icon = "image", IsElementType = true,
                    ContentProperties = [photo], Tabs = tabs
                }
            }), "Element type"));

        var pageTab = new Tab { Name = "Content", SortOrder = 1 };
        var pageTabs = new ContentType().Tabs;
        pageTabs.Insert(0, pageTab);
        var blocks = new PropertyType
        {
            Name = "Blocks", Alias = "blocks", Component = typeof(BlockListEditorProperty).FullName,
            ComponentAlias = new BlockListEditorProperty().Alias, TabId = pageTab.Id, TabAlias = pageTab.Alias, SortOrder = 1,
            Settings = JsonSerializer.Serialize(new BlockListEditorSettingsModel { AllowedElementTypeIds = [element.Id] })
        };
        var pageType = await site.Data.AsAdministratorAsync(async sp => Ok(await content(sp).SaveContentTypeAsync(
            new SaveContentTypeParameters
            {
                ContentType = new ContentType
                {
                    Name = $"Block page {tag}", Alias = $"blockPage{tag}", Icon = "web", ContentProperties = [blocks], Tabs = pageTabs
                }
            }), "Page type"));
        await site.Data.AllowUnderLegalAsync(pageType.Id);

        var picked = JsonSerializer.Serialize(new[] { imageId });
        ContentItem Block(string name)
        {
            var block = new ContentItem
            {
                Name = name, ContentTypeId = element.Id, ContentTypeAlias = element.Alias, IsNestedContent = true, Published = true
            };
            block.PropertyData.Add(new ContentPropertyValue
                { ContentId = block.Id, Alias = "photo", ContentTypePropertyId = photo.Id, Value = picked });
            return block;
        }

        var first = Block("Feature with a photo");
        var second = Block("Another photo block");
        var pageName = $"Blocks use it {tag}";
        var page = new ContentItem
        {
            Name = pageName, ContentTypeId = pageType.Id, ContentTypeAlias = pageType.Alias, ParentId = site.Data.LegalId, Published = true
        };
        page.PropertyData.Add(new ContentPropertyValue
        {
            ContentId = page.Id, Alias = "blocks", ContentTypePropertyId = blocks.Id,
            Value = JsonSerializer.Serialize(new[] { first.Id, second.Id })
        });
        var made = new BlockPage(page.Id, pageName, pageType.Id, element.Id);
        try
        {
            await site.Data.AsAdministratorAsync(async sp => Ok(await content(sp).SaveContentAsync(
                new SaveContentParameters { Content = page, Blocks = [first, second] }), "Page"));
        }
        catch
        {
            await RemoveBlockPageAsync(made);
            throw;
        }

        return made;
    }

    // The page and its blocks for good, then the two types
    private Task RemoveBlockPageAsync(BlockPage made) => site.Data.AsAdministratorAsync(async sp =>
    {
        var content = sp.GetRequiredService<IContentService>();
        await content.DeleteContentAsync(new DeleteContentParameters { ContentId = made.PageId, MoveToRecycleBin = false });
        await content.DeleteContentTypeAsync(new DeleteContentTypeParameters { ContentTypeId = made.PageTypeId });
        await content.DeleteContentTypeAsync(new DeleteContentTypeParameters { ContentTypeId = made.ElementTypeId });
        return true;
    });

    private static T Ok<T>(HandlerResult<T> result, string what) =>
        result.Success && result.Entity != null
            ? result.Entity
            : throw new InvalidOperationException($"{what}: {string.Join("; ", result.Messages.Select(m => m.Message))}");
}
