using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using SkiaSharp;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Shared.Models;
using ContentItem = ZauberCMS.Core.Content.Models.Content;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// The Image Cropper (Roadmap D240-D244): an image's focal point and crop areas, moved with the pointer or the keys,
/// on a page and in a Media Picker pick's side panel (D253). The sample site has none: a test makes its own type, page
/// (under Features, whose type takes every type) and image, and removes them when it is done. It adds a page, so it runs with the tests that do
/// (TreeDataChangesCollection), never beside one that counts the sample site's pages.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class ImageCropperTests(AdminSite site)
{
    // ZA-751: the arrow and +/- keys move the focal point or a crop's area (the component's), and Escape on an area ends
    // its editing. Their defaults (scrolling, and Escape closing the side panel the cropper is in) were kept back by the
    // cropper's script, which comes an import and a round trip after the cropper is drawn: before it came, the key
    // scrolled the page and Escape closed the panel. The script is held here for the whole test
    [Fact]
    public async Task ZA751_the_cropper_s_keys_never_scroll_or_close_its_panel_before_its_script_came()
    {
        var made = new Made();
        var done = false;
        try
        {
            await MakeAsync(made);
            // 640 high: since the crops sit beside the image (R3.17, mock-up editors/e06-a) the page and the panel are
            // shorter, and at 900 neither scrolled, so the test could not see a key scroll them
            await using var context = await site.NewContextAsync(1440, 640);
            var page = await context.NewPageAsync();
            page.Dialog += (_, dialog) => _ = dialog.AcceptAsync();
            var script = await HeldScript.HoldAsync(page, "/Editors/ImageCropperProperty.");
            try
            {
                await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{made.PageId}");
                await page.Locator("input.zauber-name-field").WaitForAsync();
                await AdminPage.WaitForLoadedAsync(page);

                // The page's cropper: an arrow key on the focal point moves it and does not scroll the page
                var focal = page.Locator(".zauber-cropper .zauber-cropper-focal").First;
                await AssertTheKeyDoesNotScrollAsync(page, focal);

                // A pick's crops, in a side panel: an arrow key on a crop's area does not scroll the panel, and Escape
                // there ends the area's editing and leaves the panel open
                await page.Locator("button[aria-label^=\"Focal point and crops of\"]").First.ClickAsync();
                var panel = page.Locator("[data-zauber-panel]");
                await Assertions.Expect(panel).ToHaveCountAsync(1);
                await panel.Locator(".zauber-cropper-crop").First.ClickAsync();
                var area = panel.Locator(".zauber-cropper-move");
                await AssertTheKeyDoesNotScrollAsync(page, area);

                await area.FocusAsync();
                await page.Keyboard.PressAsync("Escape");
                await Assertions.Expect(area).ToHaveCountAsync(0);
                await page.EvaluateAsync("() => new Promise(r => setTimeout(r, 500))");
                await Assertions.Expect(panel).ToHaveCountAsync(1);
                await AdminPage.AssertNoErrorAsync(page);
            }
            finally
            {
                script.Release();
            }

            done = true;
        }
        finally
        {
            // Said only when the test got through: a failure of its own is not hidden by this one
            var left = await RemoveAsync(made);
            Assert.True(!done || left.Count == 0, "The test's data was not all removed: " + string.Join("; ", left));
        }
    }

    // ZA-854: the folder open in the media panel is where its Upload tab uploads; it was never taken, so the tab always
    // uploaded to the top level. Since R6.6 (e05-b, e05-d) the panel is a grid where a folder's card opens it, and the
    // Upload tab uploads on drop or pick at once (R6.2), then shows the folder with the new image chosen
    [Fact]
    public async Task ZA854_the_media_panel_uploads_into_the_folder_clicked_in_its_tree()
    {
        var made = new Made();
        var done = false;
        try
        {
            await MakeAsync(made);
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{made.PageId}");
            await page.Locator("input.zauber-name-field").WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);

            // The cropper's Change image opens the media panel; the folder's card opens it, and it is the Upload
            // tab's folder
            await page.Locator(".zauber-cropper").GetByRole(AriaRole.Button, new() { Name = "Change image" }).ClickAsync();
            var panel = page.Locator("[data-zauber-panel]");
            var folder = $"ZA-751 {made.Tag}";
            await panel.Locator(".zauber-mcard", new() { HasText = folder }).ClickAsync();
            await Assertions.Expect(panel.Locator(".zauber-media-path [aria-current]")).ToHaveTextAsync(folder);
            await panel.GetByRole(AriaRole.Tab, new() { Name = "Upload" }).ClickAsync();
            await Assertions.Expect(panel.Locator(".zauber-upload-where")).ToContainTextAsync(folder);

            // The file chosen uploads at once into the folder; the Media tab then shows it chosen (a picker of one)
            using var bitmap = new SKBitmap(40, 30);
            bitmap.Erase(new SKColor(0x1F, 0x3A, 0x8A));
            using var png = bitmap.Encode(SKEncodedImageFormat.Png, 100);
            await panel.Locator("input[type=file]").SetInputFilesAsync(new FilePayload
                { Name = $"za854-{made.Tag}.png", MimeType = "image/png", Buffer = png.ToArray() });
            await Assertions.Expect(panel.Locator(".zauber-mcard[aria-pressed=true] .zauber-mcard-name")).ToHaveTextAsync($"za854-{made.Tag}.png");
            await Assertions.Expect(panel.Locator(".zauber-media-path [aria-current]")).ToHaveTextAsync(folder);

            var saved = await UploadedAsync(made);
            Assert.Equal([$"za854-{made.Tag}.png"], saved.Select(m => m.Name));
            await AdminPage.AssertNoErrorAsync(page);
            done = true;
        }
        finally
        {
            foreach (var media in await UploadedAsync(made))
            {
                await site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IMediaService>().DeleteMediaAsync(
                    new DeleteMediaParameters { MediaId = media.Id, MoveToRecycleBin = false }));
            }

            var left = await RemoveAsync(made);
            Assert.True(!done || left.Count == 0, "The test's data was not all removed: " + string.Join("; ", left));
        }
    }

    // What was uploaded into the test's folder: everything in it but the test's own image
    private Task<List<MediaItem>> UploadedAsync(Made made) => made.FolderId is not { } folderId
        ? Task.FromResult(new List<MediaItem>())
        : site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<IMediaService>().QueryMediaAsync(
                new QueryMediaParameters { WhereClause = m => m.ParentId == folderId && m.Id != made.ImageId, AmountPerPage = 50 }))
            .Items.ToList());

    // The element's scroller (its nearest ancestor that scrolls, else the page): where it is and how far it goes
    private const string Scroller =
        "el => { let s = el.parentElement; " +
        "while (s && s !== document.body && !(s.scrollHeight > s.clientHeight + 1 && /(auto|scroll)/.test(getComputedStyle(s).overflowY))) s = s.parentElement; " +
        "if (!s || s === document.body) s = document.scrollingElement; " +
        "return [s.scrollTop, s.scrollHeight - s.clientHeight]; }";

    private static async Task AssertTheKeyDoesNotScrollAsync(IPage page, ILocator control)
    {
        await control.WaitForAsync();
        // The image drawn, at its height: what makes the page or the panel round it scroll
        await page.WaitForFunctionAsync(
            "() => [...document.querySelectorAll('.zauber-cropper-image')].every(i => i.complete && i.naturalHeight > 0)");
        await control.FocusAsync();
        var (top, max) = await ScrollOfAsync(control);
        Assert.True(max > 0, "Nothing round the cropper scrolls: the test cannot see a scroll");
        // Down when there is room below, else up
        await page.Keyboard.PressAsync(top < max - 1 ? "ArrowDown" : "ArrowUp");
        await page.EvaluateAsync("() => new Promise(r => setTimeout(r, 500))");
        Assert.Equal(top, (await ScrollOfAsync(control)).Top, 0.5);
    }

    private static async Task<(double Top, double Max)> ScrollOfAsync(ILocator control)
    {
        var at = await control.EvaluateAsync<double[]>(Scroller);
        return (at[0], at[1]);
    }

    // ---- The test's own data: an image in a folder of its own, a type with an Image Cropper and a Media Picker whose
    //      picks have crops, and a page of it under Legal ----

    private sealed class Made
    {
        public string Tag { get; } = Guid.NewGuid().ToString("N")[..8];
        public Guid? FolderId { get; set; }
        public Guid? ImageId { get; set; }
        public Guid? TypeId { get; set; }
        public Guid? PageId { get; set; }
    }

    private async Task MakeAsync(Made made)
    {
        var ct = TestContext.Current.CancellationToken;
        var folder = await site.Data.AsAdministratorAsync(async sp => Ok(await sp.GetRequiredService<IMediaService>()
            .SaveMediaAsync(new SaveMediaParameters
            {
                MediaToSave = new MediaItem { Name = $"ZA-751 {made.Tag}", MediaType = MediaType.Folder }
            }, ct), "Folder"));
        made.FolderId = folder.Id;

        // Portrait, so the page round the cropper is taller than the window
        var image = await site.Data.AsAdministratorAsync(async sp => Ok(await sp.GetRequiredService<IMediaService>()
            .SaveMediaAsync(new SaveMediaParameters
            {
                FileToSave = SampleFiles.Image($"za751-{made.Tag}.png", 1200, 1600, new SKColor(0x1F, 0x3A, 0x8A),
                    new SKColor(0x0E, 0x9F, 0x8E)),
                ParentFolderId = folder.Id
            }, ct), "Image"));
        made.ImageId = image.Id;

        List<ImageCropDefinition> crops = [new() { Alias = "banner", Width = 1200, Height = 400 }];
        var tab = new Tab { Name = "Content", SortOrder = 1 };
        var tabs = new ContentType().Tabs;
        tabs.Insert(0, tab);
        var cropper = Property("Picture", "picture", tab, 1, new ImageCropperProperty(),
            JsonSerializer.Serialize(new ImageCropperSettings { Crops = crops }));
        var picker = Property("Pictures", "pictures", tab, 2, new MediaPickerProperty(),
            JsonSerializer.Serialize(new MediaPickerSettings { MaxAllowed = 1, EnableLocalFocalPoint = true, Crops = crops }));
        var type = await site.Data.AsAdministratorAsync(async sp => Ok(await sp.GetRequiredService<IContentService>()
            .SaveContentTypeAsync(new SaveContentTypeParameters
            {
                ContentType = new ContentType
                {
                    Name = $"ZA-751 cropper {made.Tag}", Alias = $"za751Cropper{made.Tag}", Icon = "crop",
                    ContentProperties = [cropper, picker], Tabs = tabs
                }
            }, ct), "Type"));
        made.TypeId = type.Id;

        var content = new ContentItem
        {
            // Under Features: a Landing page names no allowed child types, so it takes this type, which a Content page
            // such as Legal doesn't (a new page goes only where its type is allowed, ZA-915)
            Name = $"ZA-751 cropper {made.Tag}", ContentTypeId = type.Id, ContentTypeAlias = type.Alias,
            ParentId = site.Data.FeaturesId, Published = true
        };
        content.PropertyData.Add(new ContentPropertyValue
        {
            ContentId = content.Id, Alias = "picture", ContentTypePropertyId = cropper.Id,
            Value = new ImageCropperValue { MediaId = image.Id, Src = image.Url }.ToJson()
        });
        content.PropertyData.Add(new ContentPropertyValue
        {
            ContentId = content.Id, Alias = "pictures", ContentTypePropertyId = picker.Id,
            Value = JsonSerializer.Serialize(new[] { image.Id })
        });
        var saved = await site.Data.AsAdministratorAsync(async sp => Ok(await sp.GetRequiredService<IContentService>()
            .SaveContentAsync(new SaveContentParameters { Content = content, Blocks = [] }, ct), "Page"));
        made.PageId = saved.Id;
    }

    // Removes what was made, the page first (its type cannot go while it has one); what could not go is returned
    private Task<List<string>> RemoveAsync(Made made) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var left = new List<string>();
            var content = sp.GetRequiredService<IContentService>();
            if (made.PageId is { } pageId && !(await content.DeleteContentAsync(
                    new DeleteContentParameters { ContentId = pageId, MoveToRecycleBin = false })).Success)
            {
                left.Add("the page");
            }

            if (made.TypeId is { } typeId && !(await content.DeleteContentTypeAsync(
                    new DeleteContentTypeParameters { ContentTypeId = typeId })).Success)
            {
                left.Add("the content type");
            }

            // The image with its file, then its folder (a folder goes only when it is empty)
            var media = sp.GetRequiredService<IMediaService>();
            if (made.ImageId is { } imageId && !(await media.DeleteMediaAsync(
                    new DeleteMediaParameters { MediaId = imageId, MoveToRecycleBin = false })).Success)
            {
                left.Add("the image");
            }

            if (made.FolderId is { } folderId && !(await media.DeleteMediaAsync(
                    new DeleteMediaParameters { MediaId = folderId, MoveToRecycleBin = false })).Success)
            {
                left.Add("the media folder");
            }

            return left;
        });

    private static PropertyType Property(string name, string alias, Tab tab, int sortOrder,
        ZauberCMS.Core.Content.Interfaces.IContentProperty editor, string settings) => new()
    {
        Name = name,
        Alias = alias,
        Component = editor.GetType().FullName,
        ComponentAlias = editor.Alias,
        TabId = tab.Id,
        TabAlias = tab.Alias,
        SortOrder = sortOrder,
        Settings = settings
    };

    private static T Ok<T>(ZauberCMS.Core.Shared.Models.HandlerResult<T> result, string what) =>
        result.Success && result.Entity != null
            ? result.Entity
            : throw new InvalidOperationException($"{what}: {string.Join("; ", result.Messages.Select(m => m.Message))}");
}
