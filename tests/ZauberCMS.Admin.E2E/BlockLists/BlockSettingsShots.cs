using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.RecycleBin;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Components.Editors;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Admin.E2E.BlockLists;

/// <summary>
/// The after shots of lane p4d's screens for the lead's before/after pairs (the P4–P7 lane brief): a block's Settings
/// view (bl-20, bl-26 at 390), an element type with several tabs on its Content view (bl-21), a type without settings
/// (bl-22) and a binned page's block on its read-only Settings view (bl-23), at 1440×900 in light and dark and at 390
/// in light, named after the mock-up each matches. Gated: it runs only with <c>ZAUBER_P4D_SHOTS</c> set to the folder
/// to write to.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class BlockSettingsShots(AdminSite site)
{
    private static readonly string? Folder = Environment.GetEnvironmentVariable("ZAUBER_P4D_SHOTS");
    private static readonly string[] HeroTabs = ["Content", "Image", "Button"];

    [Fact]
    public async Task Take_the_after_shots()
    {
        Assert.SkipWhen(string.IsNullOrWhiteSpace(Folder), "Set ZAUBER_P4D_SHOTS to a folder to take lane p4d's shots.");
        Directory.CreateDirectory(Folder!);
        var samples = new BlockListSamples(site);
        Guid? heroId = null;
        try
        {
            var gallery = await samples.ElementTypeAsync("Image gallery");
            var look = await samples.SettingsTypeAsync("Section settings");
            var text = await samples.ElementTypeAsync("Text");
            var hero = await HeroAsync(samples.Suffix);
            heroId = hero.Id;
            var pageType = await samples.PageTypeAsync("Studio shots", new
            {
                Blocks = new object[]
                {
                    new { ElementTypeId = hero.Id, SettingsElementTypeId = look.Id },
                    new { ElementTypeId = gallery.Id, SettingsElementTypeId = look.Id },
                    new { ElementTypeId = text.Id }
                }
            });
            var heroBlock = new Content
            {
                Name = "Visit our Clerkenwell studio", ContentTypeId = hero.Id, ContentTypeAlias = hero.Alias,
                IsNestedContent = true, Published = true
            };
            foreach (var property in hero.ContentProperties)
            {
                heroBlock.PropertyData.Add(new ContentPropertyValue
                {
                    ContentId = heroBlock.Id, ContentTypePropertyId = property.Id, Alias = property.Alias!,
                    Value = property.Alias == "heading" ? "Visit our Clerkenwell studio" : "Come and see the models and the team."
                });
            }

            var studio = BlockListSamples.Block(gallery, "The studio");
            var studioSettings = BlockListSamples.SettingsRow(look, "the-studio");
            var visits = BlockListSamples.Block(text, "How visits work");
            var page1 = await samples.PageWithSettingsAsync(pageType, "Visiting the studio",
                [(heroBlock, null), (studio, studioSettings), (visits, null)], heroBlock, studio, studioSettings, visits);

            var lime = BlockListSamples.Block(gallery, "Lime in practice");
            var limeSettings = BlockListSamples.SettingsRow(look, "lime-in-practice");
            var binned = await samples.PageWithSettingsAsync(pageType, "Lime plaster, explained", [(lime, limeSettings)], lime, limeSettings);
            await BinPage.BinAsync(site, binned.Id);

            foreach (var (width, height, dark, suffix) in new[] { (1440, 900, false, "light"), (1440, 900, true, "dark"), (390, 844, false, "390-light") })
            {
                await using var context = await site.NewContextAsync(width, height, dark: dark);
                var page = await BlockSettingsTests.OpenPageAsync(context, page1);
                var narrow = width < 769;

                // bl-20 (bl-26 at 390): the gallery on its Settings view
                var panel = await EditAsync(page, "The studio");
                await BlockSettingsTests.Radio(panel.GetByRole(AriaRole.Radiogroup, new() { Name = "Block view" }), "Settings").ClickAsync();
                await panel.GetByRole(AriaRole.Textbox, new() { Name = "Anchor", Exact = true }).WaitForAsync();
                await ShootAsync(page, narrow ? "bl-26" : "bl-20", narrow ? "light" : suffix);
                await CancelAsync(page, panel);

                // bl-21: the hero, whose type has three tabs, on its Content view
                panel = await EditAsync(page, "Visit our Clerkenwell studio");
                await ShootAsync(page, "bl-21", suffix);
                await CancelAsync(page, panel);

                // bl-22: a type without settings, no views
                panel = await EditAsync(page, "How visits work");
                await ShootAsync(page, "bl-22", suffix);
                await CancelAsync(page, panel);

                // bl-23: a binned page's block on its read-only Settings view
                var bin = await BlockSettingsTests.OpenPageAsync(context, binned);
                await bin.Locator(".block-list-editor").First
                    .GetByRole(AriaRole.Button, new() { Name = "Open Lime in practice", Exact = true }).ClickAsync();
                panel = await BlockSettingsTests.LevelAsync(bin);
                await BlockSettingsTests.Radio(panel.GetByRole(AriaRole.Radiogroup, new() { Name = "Block view" }), "Settings").ClickAsync();
                await panel.GetByRole(AriaRole.Textbox, new() { Name = "Anchor", Exact = true }).WaitForAsync();
                await ShootAsync(bin, "bl-23", suffix);
            }
        }
        finally
        {
            await samples.DeleteAsync();
            if (heroId is { } id)
            {
                await site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IContentService>()
                    .DeleteContentTypeAsync(new DeleteContentTypeParameters { ContentTypeId = id }));
            }
        }
    }

    // An element type with three tabs, Content (Heading, Intro), Image and Button (bl-21's Hero)
    private async Task<ContentType> HeroAsync(string suffix)
    {
        var text = new TextProperty();
        var type = new ContentType
        {
            Name = "Hero " + suffix, Alias = "hero" + suffix, Icon = "panorama", IsElementType = true
        };
        var tabs = HeroTabs.Select((name, i) => new Tab { Name = name, SortOrder = i + 1 }).ToList();
        type.Tabs.InsertRange(0, tabs);
        var order = 0;
        foreach (var (alias, name, tab) in new[] { ("heading", "Heading", 0), ("intro", "Intro", 0), ("alt", "Image text", 1), ("button", "Button text", 2) })
        {
            type.ContentProperties.Add(new PropertyType
            {
                Name = name, Alias = alias, TabId = tabs[tab].Id, TabAlias = tabs[tab].Alias, SortOrder = order++,
                IsRequired = alias == "heading", Component = text.GetType().FullName, ComponentAlias = text.Alias
            });
        }

        return await site.Data.AsAdministratorAsync(async sp =>
        {
            var result = await sp.GetRequiredService<IContentService>().SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = type });
            return result.Entity ?? throw new InvalidOperationException(string.Join("; ", result.Messages.Select(m => m.Message)));
        });
    }

    private static async Task<ILocator> EditAsync(IPage page, string label)
    {
        await page.Locator(".zauber-ws").GetByRole(AriaRole.Button, new() { Name = $"Edit {label}", Exact = true }).ClickAsync();
        return await BlockSettingsTests.LevelAsync(page);
    }

    private static async Task CancelAsync(IPage page, ILocator panel)
    {
        await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Cancel", Exact = true }).ClickAsync();
        await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
    }

    private static async Task ShootAsync(IPage page, string name, string suffix)
    {
        // Once the panel has slid in, and the focus ring settled
        await page.WaitForTimeoutAsync(450);
        await page.ScreenshotAsync(new() { Path = Path.Combine(Folder!, $"{name}-{suffix}.png") });
    }
}
