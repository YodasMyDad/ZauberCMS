using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Parameters;

namespace ZauberCMS.Admin.E2E.Media;

/// <summary>
/// The folder view's fixes from the P6 review (lane p6f): an upload's files are not each held up by the folder's reload
/// (ZA-1265); the queue names the folder its files go to after the page moves to another folder (ZA-1266); a folder
/// renamed above this one updates the meta line and Back (ZA-1267); the Upload buttons say they wait while files upload
/// (ZA-1268). A slow list and a slow upload come from <see cref="FailableMediaService"/>'s holds. In folders of the
/// test's own, deleted when done.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class MediaFolderFixesTests(AdminSite site)
{
    private static ILocator Toast(IPage page, string text) =>
        page.Locator(".zauber-toasts > .zauber-toast").Filter(new() { HasText = text });

    private static async Task<IPage> OpenFolderAsync(IBrowserContext context, Guid folderId)
    {
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, $"/admin/media/folder/{folderId}");
        await page.Locator(".zauber-media-toolbar").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
        return page;
    }

    private static Task DropTwoAsync(IPage page, string tag) =>
        MediaTestData.DropFilesAsync(page, page.Locator(".zauber-media-canvas"),
            ($"one-{tag}.png", "image/png", MediaTestData.PngBytes()),
            ($"two-{tag}.png", "image/png", MediaTestData.PngBytes()));

    // ZA-1265: the save of each file waited for this page's reload (AppState awaits every handler, and the folder's
    // handler reloaded every page shown): with the folder's list held, the queue stopped at its first file
    [Fact]
    public async Task ZA1265_an_upload_is_not_held_up_by_the_folder_s_reload()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Busy list {data.Tag}");
        await data.ImageAsync($"before-{data.Tag}.png", folder.Id);
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await OpenFolderAsync(context, folder.Id);
        await Assertions.Expect(page.Locator(".zauber-media-grid .zauber-mcard")).ToHaveCountAsync(1);

        using (FailableMediaService.HoldFolder(folder.Id))
        {
            await DropTwoAsync(page, data.Tag);
            // Both saved while the list still loads (the list's query, the test's own too, waits for the hold)
            await Assertions.Expect(Toast(page, "2 files uploaded")).ToHaveCountAsync(1, new() { Timeout = 15000 });
        }

        Assert.Equal(3, (await data.ChildrenAsync(folder.Id)).Count);

        // The list, let go, shows them
        await Assertions.Expect(page.Locator(".zauber-media-grid .zauber-mcard")).ToHaveCountAsync(3);
        await AdminPage.AssertNoErrorAsync(page);
    }

    // ZA-1266, ZA-1268: files dropped on Hackney, then Projects opened while they upload: the queue still says they go to
    // Hackney (it said Projects, while every file was saved in Hackney); meanwhile the Upload buttons say they wait
    [Fact]
    public async Task ZA1266_the_queue_names_its_folder_after_the_page_moves_and_the_upload_buttons_wait()
    {
        await using var data = new MediaTestData(site);
        var hackney = await data.FolderAsync($"Hackney {data.Tag}");
        var projects = await data.FolderAsync($"Projects {data.Tag}", hackney.Id);
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await OpenFolderAsync(context, hackney.Id);
        var upload = page.Locator(".zauber-media-toolbar").GetByRole(AriaRole.Button, new() { Name = "Upload" });
        var queue = page.Locator(".zauber-upload-queue, .zauber-box").Filter(new() { Has = page.Locator(".zauber-upload-queue-list") });

        using (FailableMediaService.HoldSavesInto(hackney.Id))
        {
            await DropTwoAsync(page, data.Tag);
            await Assertions.Expect(queue.Locator("h2")).ToHaveTextAsync($"Uploading 2 files to Hackney {data.Tag}");
            // ZA-1268: the Upload button takes no more files now, and says why; it keeps the focus (aria-disabled)
            await Assertions.Expect(upload).ToHaveAttributeAsync("aria-disabled", "true");
            await Assertions.Expect(upload).ToHaveAttributeAsync("title", "Files are uploading: wait until they're done");

            // Another folder opened while they upload (its card): the same page, another folder
            await page.Locator($"a[data-zauber-media-item=\"{projects.Id:D}\"]").ClickAsync();
            await AdminPage.WaitForUrlAsync(page, url => url.Contains(projects.Id.ToString(), StringComparison.OrdinalIgnoreCase));
            await Assertions.Expect(page.Locator(".zauber-ws-head h1")).ToHaveTextAsync($"Projects {data.Tag}");
            await Assertions.Expect(queue.Locator("h2")).ToHaveTextAsync($"Uploading 2 files to Hackney {data.Tag}");
            // Projects is empty: its Upload files waits too
            await Assertions.Expect(page.Locator(".zauber-empty").GetByRole(AriaRole.Button, new() { Name = "Upload files" }))
                .ToHaveAttributeAsync("aria-disabled", "true");
        }

        await Assertions.Expect(Toast(page, "2 files uploaded")).ToHaveCountAsync(1);
        Assert.Equal(3, (await data.ChildrenAsync(hackney.Id)).Count);
        Assert.Empty(await data.ChildrenAsync(projects.Id));
        await Assertions.Expect(upload).Not.ToHaveAttributeAsync("aria-disabled", "true");
        await AdminPage.AssertNoErrorAsync(page);
    }

    // ZA-1274: while files upload in the Upload media panel its drop zone was drawn at the disabled opacity, which
    // e05-d and g06-c do not draw, and its text failed the contrast (axe color-contrast)
    [Fact]
    public async Task ZA1274_the_upload_panel_s_drop_zone_keeps_its_contrast_while_files_upload()
    {
        await using var data = new MediaTestData(site);
        var folder = await data.FolderAsync($"Panel busy {data.Tag}");
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await OpenFolderAsync(context, folder.Id);
        await page.Locator(".zauber-ws-actions .rz-splitbutton").GetByRole(AriaRole.Button, new() { Name = "More create options" }).ClickAsync();
        await page.Locator(".rz-splitbutton-menu").GetByText("Upload media…").ClickAsync();
        var panel = await SidebarTree.PanelAsync(page);

        using (FailableMediaService.HoldSavesInto(folder.Id))
        {
            await panel.Locator("input[type=file]").SetInputFilesAsync([
                new FilePayload { Name = $"one-{data.Tag}.png", MimeType = "image/png", Buffer = MediaTestData.PngBytes() },
                new FilePayload { Name = $"two-{data.Tag}.png", MimeType = "image/png", Buffer = MediaTestData.PngBytes() }
            ]);
            await Assertions.Expect(panel.Locator(".zauber-upload-drop.is-busy")).ToHaveCountAsync(1);
            var violations = await AxeReport.RunAsync(page);
            Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations.Select(v =>
                $"{v.Rule}: {v.Help} " + string.Join(" | ", v.Nodes.Select(n => n.Target)))));
        }

        await Assertions.Expect(Toast(page, "2 files uploaded")).ToHaveCountAsync(1);
        await AdminPage.AssertNoErrorAsync(page);
    }

    // ZA-1267: a folder above this one renamed elsewhere (the tree, another editor): the meta line and Back follow; they
    // said the old name until the page was opened again
    [Fact]
    public async Task ZA1267_a_folder_renamed_above_updates_the_place_and_back()
    {
        await using var data = new MediaTestData(site);
        var projects = await data.FolderAsync($"Projects {data.Tag}");
        var hackney = await data.FolderAsync($"Hackney {data.Tag}", projects.Id);
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await OpenFolderAsync(context, hackney.Id);
        await Assertions.Expect(page.Locator(".zauber-ws-head .zauber-ws-meta"))
            .ToHaveTextAsync($"Media folder · Projects {data.Tag} › Hackney {data.Tag}");

        await site.Data.AsAdministratorAsync(async sp =>
        {
            var media = sp.GetRequiredService<IMediaService>();
            var stored = (await media.GetMediaAsync(new GetMediaParameters { Id = projects.Id }))!;
            stored.Name = $"Clients {data.Tag}";
            var result = await media.SaveMediaAsync(new SaveMediaParameters { MediaToSave = stored, IsUpdate = true });
            Assert.True(result.Success);
            return true;
        });

        await Assertions.Expect(page.Locator(".zauber-ws-head .zauber-ws-meta"))
            .ToHaveTextAsync($"Media folder · Clients {data.Tag} › Hackney {data.Tag}");
        await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = $"Back to Clients {data.Tag}" })).ToHaveCountAsync(1);
        await AdminPage.AssertNoErrorAsync(page);
    }
}
