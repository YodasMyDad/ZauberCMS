using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Media.Models;

namespace ZauberCMS.Admin.E2E.PropertySettings;

/// <summary>
/// The after shots of lane p5b's screens for the lead's before/after pairs (the P4–P7 lane brief): the editor picker
/// and each property settings panel at 1440×900 in light and dark and at 390 in light, named after the mock-up each
/// matches. Gated: it runs only with <c>ZAUBER_P5B_SHOTS</c> set to the folder to write to.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class PropertySettingsShots(AdminSite site)
{
    private static readonly string? Folder = Environment.GetEnvironmentVariable("ZAUBER_P5B_SHOTS");

    [Fact]
    public async Task Take_the_after_shots()
    {
        Assert.SkipWhen(string.IsNullOrWhiteSpace(Folder), "Set ZAUBER_P5B_SHOTS to a folder to take lane p5b's shots.");
        Directory.CreateDirectory(Folder!);

        var panels = Panels;
        var type = await SettingsTypes.MakeAsync(site, "Article shots", panels.Select(p => (p.Name, p.Editor, p.Settings)).ToArray());
        try
        {
            foreach (var (shot, name, _, _) in panels)
            {
                await ShootAsync(type.Id, shot, name, null);
            }

            // The list's Data view: manual data, a data source, and manual data at 390
            await ShootAsync(type.Id, "f10-j", "Services", async (_, panel) =>
                await panel.GetByRole(AriaRole.Tab, new() { Name = "Data" }).ClickAsync());
            await ShootAsync(type.Id, "f10-j-b", "Services", async (page, panel) =>
            {
                await panel.GetByRole(AriaRole.Tab, new() { Name = "Data" }).ClickAsync();
                await panel.Locator(".zauber-list-source button", new() { HasText = "Datasource" }).ClickAsync();
                await panel.Locator(".zauber-list-datasource .rz-dropdown").ClickAsync();
                await page.Locator(".rz-dropdown-item", new() { HasText = "Countries data" }).ClickAsync();
            });

            // The picker, and its search
            await ShootPickerAsync(type.Id, "t02-a", null);
            await ShootPickerAsync(type.Id, "t02-b", "picker");

            // Validation and Change alias, from the first property's row
            await ShootAsync(type.Id, "t03-b", "Author", null, "Validation of Author");
            await ShootAsync(type.Id, "t03-c", null, null, "Change the alias " + type.ContentProperties[0].Alias);
        }
        finally
        {
            await SettingsTypes.DeleteAsync(site, type.Id);
        }
    }

    private async Task ShootAsync(Guid typeId, string shot, string? name, Func<IPage, ILocator, Task>? then, string? opener = null)
    {
        foreach (var (width, height, dark, suffix) in Sizes)
        {
            await using var context = await site.NewContextAsync(width, height, dark: dark);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/structure/updatecontentype/{typeId}");
            await AdminPage.WaitForLoadedAsync(page);
            await page.GetByRole(AriaRole.Button, new() { Name = opener ?? $"Edit the settings of {name}", Exact = true }).First.ClickAsync();
            var panel = page.Locator("[data-zauber-panel]").Last;
            await panel.WaitForAsync();
            if (then != null)
            {
                await then(page, panel);
            }

            await SettleAsync(page);
            await page.ScreenshotAsync(new() { Path = Path.Combine(Folder!, $"{shot}-{suffix}.png") });
        }
    }

    private async Task ShootPickerAsync(Guid typeId, string shot, string? search)
    {
        foreach (var (width, height, dark, suffix) in Sizes)
        {
            await using var context = await site.NewContextAsync(width, height, dark: dark);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/structure/updatecontentype/{typeId}");
            await AdminPage.WaitForLoadedAsync(page);
            await page.GetByRole(AriaRole.Button, new() { Name = "Add property", Exact = true }).First.ClickAsync();
            var panel = page.Locator("[data-zauber-panel]").Last;
            await panel.WaitForAsync();
            if (search != null)
            {
                await panel.GetByRole(AriaRole.Searchbox).FillAsync(search);
            }

            await SettleAsync(page);
            var file = width == 390 && shot == "t02-a" ? "t10-b" : shot;
            await page.ScreenshotAsync(new() { Path = Path.Combine(Folder!, $"{file}-{suffix}.png") });
        }
    }

    private static async Task SettleAsync(IPage page)
    {
        await AdminPage.WaitForLoadedAsync(page);
        await page.EvaluateAsync("() => new Promise(r => setTimeout(r, 600))");
    }

    /// <summary>The settings panels drawn in <c>editor-settings/f10-*</c>: the mock-up, the property and its editor.</summary>
    internal static readonly (string Shot, string Name, IContentProperty Editor, object? Settings)[] Panels =
    [
        ("f10-a", "Author", new ContentPickerProperty(), new ContentPickerSettings { MaxAllowed = 1 }),
        ("f10-c", "Embed code", new CodeEditorProperty(), new CodeEditorPropertySettingsModel()),
        ("f10-d", "Accent colour", new ColourThemePickerProperty(), new ColourThemePickerSettings { HexColours = ["#1F3A5F", "#C8553D", "#3F6E4E", "#E9DFCF", "#2B2B2B"] }),
        ("f10-e", "Event date", new DatePickerProperty(), new DatePickerPropertySettingsModel { MaxDate = new DateTime(2027, 12, 31) }),
        ("f10-f", "Writing guide", new EditorNotesProperty(), new EditorNotesSettingsModel { Title = "Writing for the journal", Note = "<p>Keep headlines under 60 characters.</p>" }),
        ("f10-g", "Location", new GoogleMapsProperty(), new GoogleMapsSettingsModel()),
        ("f10-h", "Hero image", new ImageCropperProperty(), new ImageCropperSettings { Crops = [new() { Alias = "card", Width = 640, Height = 400 }, new() { Alias = "hero", Width = 1920, Height = 800 }] }),
        ("f10-i", "Services", new CheckboxListProperty(), new ListPropertySettingsModel { Items = [new DataListItem { Name = "Architecture", Value = "architecture" }, new DataListItem { Name = "Interiors", Value = "interiors" }, new DataListItem { Name = "Planning", Value = "planning" }, new DataListItem { Name = "Retrofit", Value = "retrofit" }] }),
        ("f10-k", "Gallery", new MediaPickerProperty(), new MediaPickerSettings { MaxAllowed = 12 }),
        ("f10-l", "Floor area", new NumericProperty(), new NumericPropertySettingsModel { Min = 0, Max = 5000, Step = "0.5", Format = "### m2" }),
        ("f10-m", "Score", new RatingProperty(), new RatingPropertySettingsModel { AmountOfStars = 5 }),
        ("f10-n", "Body", new RichTextEditorProperty(), new RichTextEditorSettingsModel()),
        ("f10-o", "Tags", new TagsProperty(), new TagPropertySettingsModel()),
        ("f10-p", "Page title", new TextProperty(), new TextContentSettingsModel { MaxLength = 60 }),
        ("f10-q", "Intro", new TinyMceProperty(), new TinyMcePropertySettingsModel()),
        ("f10-r", "Story", new ZauberCMSEditorProperty(), new ZauberCMSEditorSettingsModel())
    ];

    internal static readonly (int Width, int Height, bool Dark, string Suffix)[] Sizes =
    [
        (1440, 900, false, "light"),
        (1440, 900, true, "dark"),
        (390, 844, false, "390-light")
    ];
}
