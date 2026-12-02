using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Admin.E2E.Workspace;
using ZauberCMS.Components.Editors;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Membership.Models;

namespace ZauberCMS.Admin.E2E.Media;

/// <summary>
/// The after shots of lane p6b's screens for the lead's before/after pairs (the P4–P7 lane brief): the media item's
/// workspace as media/g05-a…g05-g, k07-a and k07-b, at 1440×900 in light and dark and at 390 in light, named after the
/// mock-up each matches. Gated: it runs only with <c>ZAUBER_P6B_SHOTS</c> set to the folder to write to.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class MediaItemShots(AdminSite site)
{
    private static readonly string? Folder = Environment.GetEnvironmentVariable("ZAUBER_P6B_SHOTS");

    [Fact]
    public async Task Take_the_after_shots()
    {
        Assert.SkipWhen(string.IsNullOrWhiteSpace(Folder), "Set ZAUBER_P6B_SHOTS to a folder to take lane p6b's shots.");
        Directory.CreateDirectory(Folder!);
        await using var data = new MediaTestData(site);
        var projects = await data.FolderAsync($"Projects {data.Tag}");
        var hackney = await data.FolderAsync("Hackney", projects.Id);
        var sash = await data.ImageAsync("sash-window.png", hackney.Id, 1536, 1024);
        var pdf = await data.PdfAsync("planning-statement.pdf", hackney.Id);
        var hero = await data.ImageAsync("hero-draft.png", hackney.Id, 1536, 1024);
        var oldPlan = await data.PdfAsync("old-site-plan.pdf", hackney.Id);
        await site.Data.AsAdministratorAsync(async sp =>
        {
            var db = sp.GetRequiredService<IZauberDbContext>();
            // The image's alt text and focal point as g05-a draws them
            var stored = await db.Medias.SingleAsync(m => m.Id == sash.Id);
            stored.AltTag = "Timber sash window with slim triple glazing";
            stored.SetFocalPoint(new ImageCropperFocalPoint { Left = 0.5m, Top = 0.36m });
            db.Entry(stored).Property(nameof(stored.ExtendedData)).IsModified = true;
            var heroStored = await db.Medias.SingleAsync(m => m.Id == hero.Id);
            heroStored.AltTag = "Street front at dusk, Hackney";
            return await db.SaveChangesAsync();
        });

        // Who uses it (g05-b): three pages, one in the bin, and a member; the binned PDF used by one page (k07-b)
        var pages = new List<EditorTestPage>();
        foreach (var name in new[] { "Retrofit first: a Victorian terrace in Hackney", "Hackney terrace", "Lime plaster, explained" })
        {
            pages.Add(await EditorTestPage.CreateAsync(site, name,
                new EditorTestProperty("Photo", "photo", new MediaPickerProperty(), Value: JsonSerializer.Serialize(new[] { sash.Id }))));
        }

        pages.Add(await EditorTestPage.CreateAsync(site, "Contact",
            new EditorTestProperty("Plan", "plan", new MediaPickerProperty(), Value: JsonSerializer.Serialize(new[] { oldPlan.Id }))));
        var member = new UserPropertyValue { UserId = site.Data.EditorUserId, Alias = "photo", Value = JsonSerializer.Serialize(new[] { sash.Id }) };
        try
        {
            await site.Data.AsAdministratorAsync(async sp =>
            {
                await sp.GetRequiredService<IContentService>().DeleteContentAsync(
                    new DeleteContentParameters { ContentId = pages[2].PageId, MoveToRecycleBin = true });
                var db = sp.GetRequiredService<IZauberDbContext>();
                db.UserPropertyValues.Add(member);
                await db.SaveChangesAsync();
                var media = sp.GetRequiredService<IMediaService>();
                await media.DeleteMediaAsync(new DeleteMediaParameters { MediaId = hero.Id, MoveToRecycleBin = true });
                return await media.DeleteMediaAsync(new DeleteMediaParameters { MediaId = oldPlan.Id, MoveToRecycleBin = true });
            });

            await ShootAsync("g05-a", "g05-g", sash.Id, _ => Task.CompletedTask);
            await ShootAsync("g05-b", null, sash.Id, InfoAsync);
            await ShootAsync("g05-c", null, pdf.Id, async page =>
            {
                await page.Locator("[data-zauber-actions]").ClickAsync();
                await page.Locator(".rz-context-menu").WaitForAsync();
            });
            await ShootAsync("g05-e", null, pdf.Id, InfoAsync);
            await ShootAsync("g05-f", null, sash.Id, async page =>
            {
                await page.Locator("[data-zauber-media-details]").GetByRole(AriaRole.Button, new() { Name = "Remove image" }).ClickAsync();
                await page.Locator(".zauber-ws > .zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();
                await page.Locator(".zauber-mfile-drop.is-invalid").WaitForAsync();
                await page.Locator(".zauber-ws-scroll").EvaluateAsync("e => e.scrollTo(0, 0)");
            });
            await ShootAsync("k07-a", null, hero.Id, _ => Task.CompletedTask);
            await ShootAsync("k07-b", null, oldPlan.Id, InfoAsync);
        }
        finally
        {
            await site.Data.AsAdministratorAsync(async sp =>
            {
                var db = sp.GetRequiredService<IZauberDbContext>();
                return await db.UserPropertyValues.Where(v => v.Id == member.Id).ExecuteDeleteAsync();
            });
            foreach (var page in pages)
            {
                await page.RemoveAsync();
            }
        }
    }

    // The SVG (g05-d) has no file the default settings take: MediaItemTests makes one in Svg_info_has_no_dimensions
    private static async Task InfoAsync(IPage page)
    {
        await page.Locator(".zauber-ws-head .zauber-viewbar").GetByRole(AriaRole.Radio, new() { Name = "Info" }).ClickAsync();
        await page.Locator("[data-zauber-info-card=\"general\"]").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
    }

    private async Task ShootAsync(string mockup, string? narrowMockup, Guid mediaId, Func<IPage, Task> scene)
    {
        foreach (var (width, height, dark, name) in new[]
                 {
                     (1440, 900, false, $"{mockup}-light"), (1440, 900, true, $"{mockup}-dark"),
                     (390, 844, false, narrowMockup != null ? $"{narrowMockup}-light" : $"{mockup}-390-light")
                 })
        {
            await using var context = await site.NewContextAsync(width, height, dark: dark);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/media/updatemedia/{mediaId}");
            await page.Locator(".zauber-ws-head .zauber-name-input").WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
            await scene(page);
            // Finite animations only: an endless one (a spinner) is drawn as it stands
            // Timed animations only: the band's shadow follows the scroll (a scroll timeline), a spinner never ends
            await page.WaitForFunctionAsync(
                "() => !document.getAnimations().some(a => a.playState === 'running' && a.timeline === document.timeline && " +
                "a.effect?.getTiming().iterations !== Infinity)");
            await page.WaitForFunctionAsync("() => [...document.querySelectorAll('.zauber-ws img')].every(i => i.complete)");
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(Folder!, name + ".png") });
        }
    }
}
