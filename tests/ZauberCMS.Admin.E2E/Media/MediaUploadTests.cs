using System.Text;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;

namespace ZauberCMS.Admin.E2E.Media;

/// <summary>
/// Upload on drop (UI redesign R6.2; guide §6.12, §7.8; RV-5, RV-41; mock-ups screens-05-12/s07-c drag over, s07-d the
/// queue and the refused list, s07-g, media/g06-c): files dropped anywhere on the folder view, or chosen with its
/// Upload button, upload at once; a file refused is listed with its reason and never queued; when the queue is done a
/// toast says how many were uploaded and the folder shows them. In a folder of the test's own, deleted when done.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class MediaUploadTests(AdminSite site)
{
    private static ILocator Cards(IPage page) => page.Locator(".zauber-media-grid > li > .zauber-mcard");

    [Fact]
    public async Task Drop_two_files_uploads_both_and_reports_bad_type()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Drop {data.Tag}");

        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, $"/admin/media/folder/{folder.Id}");
        await page.Locator(".zauber-media-toolbar").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
        // The empty folder: its line and Upload files (s10-a)
        await Assertions.Expect(page.Locator(".zauber-empty h2")).ToHaveTextAsync($"Drop {data.Tag} is empty");

        // Files dragged over the canvas show where they go (s07-c)
        var canvas = page.Locator(".zauber-media-canvas");
        var png = MediaTestData.PngBytes();
        var transfer = await page.EvaluateHandleAsync("() => { const dt = new DataTransfer(); dt.items.add(new File(['x'], 'a.png', { type: 'image/png' })); return dt; }");
        await canvas.DispatchEventAsync("dragenter", new Dictionary<string, object> { ["dataTransfer"] = transfer });
        await Assertions.Expect(canvas).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("is-dragover"));
        await Assertions.Expect(page.Locator(".zauber-media-drop-title")).ToHaveTextAsync($"Drop files to upload to Drop {data.Tag}");
        await Assertions.Expect(page.Locator(".zauber-media-drop-title")).ToBeVisibleAsync();
        await canvas.DispatchEventAsync("dragleave", new Dictionary<string, object> { ["dataTransfer"] = transfer });
        await Assertions.Expect(canvas).Not.ToHaveClassAsync(new System.Text.RegularExpressions.Regex("is-dragover"));

        // Two images and a type the site doesn't take, dropped at once
        await MediaTestData.DropFilesAsync(page, canvas,
            ($"first-{data.Tag}.png", "image/png", png),
            ($"second-{data.Tag}.png", "image/png", png),
            ($"scan-{data.Tag}.heic", "image/heic", Encoding.ASCII.GetBytes("not an image")));

        // The refused file is listed with its reason, never queued (s07-d)
        var refused = page.Locator(".zauber-upload-refused");
        await Assertions.Expect(refused.Locator(".zauber-alert-title")).ToHaveTextAsync("These files weren't added");
        await Assertions.Expect(refused.Locator("li")).ToHaveTextAsync([$"scan-{data.Tag}.heic – This type of file isn't allowed."]);
        await Assertions.Expect(refused.Locator("li b")).ToHaveTextAsync($"scan-{data.Tag}.heic");

        // Both uploaded, one at a time: the toast, then the folder shows them
        await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast").Filter(new() { HasText = "2 files uploaded" })).ToHaveCountAsync(1);
        await Assertions.Expect(Cards(page).Locator(".zauber-mcard-name")).ToHaveCountAsync(2);
        var stored = await data.ChildrenAsync(folder.Id);
        Assert.Equal([$"first-{data.Tag}.png", $"second-{data.Tag}.png"], stored.Select(m => m.Name));
        // The queue went when it was done; Close takes the refused list away
        await Assertions.Expect(page.Locator(".zauber-upload-queue-list")).ToHaveCountAsync(0);
        await refused.GetByRole(AriaRole.Button, new() { Name = "Close" }).ClickAsync();
        await Assertions.Expect(refused).ToHaveCountAsync(0);

        // The Upload button is the keyboard's way: it opens the file chooser, and the file chosen uploads at once
        var chooser = await page.RunAndWaitForFileChooserAsync(() =>
            page.Locator(".zauber-media-toolbar").GetByRole(AriaRole.Button, new() { Name = "Upload" }).ClickAsync());
        await chooser.SetFilesAsync(new FilePayload { Name = $"third-{data.Tag}.png", MimeType = "image/png", Buffer = png });
        await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast").Filter(new() { HasText = "1 file uploaded" })).ToHaveCountAsync(1);
        await Assertions.Expect(Cards(page)).ToHaveCountAsync(3);
        await AdminPage.AssertNoErrorAsync(page);
    }
}
