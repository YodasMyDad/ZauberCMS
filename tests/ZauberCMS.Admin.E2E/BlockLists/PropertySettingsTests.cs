using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Admin.E2E.BlockLists;

/// <summary>
/// The Block List's settings in the type editor's property settings panel (UI redesign R4.10c; mock-ups
/// editor-settings/f10-b, f10-b-2, f10-b-6), end to end: Add block type opens the element-type picker, the type
/// chosen is a row whose settings type is chosen from a drop-down; the number of blocks and the Add button's label;
/// Remove asks first; the panel's Save, then the type's, store them as <c>Blocks</c> rows. The test makes its own types
/// and deletes them, so it runs with the tests that change the sample data.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class PropertySettingsTests(AdminSite site)
{
    [Fact]
    public async Task Block_list_settings_types_save()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var promo = await TypeAsync(new ContentType { Name = "Promo " + suffix, Alias = "promo" + suffix, Icon = "campaign", IsElementType = true });
        var quote = await TypeAsync(new ContentType { Name = "Quote " + suffix, Alias = "quote" + suffix, Icon = "format_quote", IsElementType = true });
        var look = await TypeAsync(new ContentType { Name = "Look " + suffix, Alias = "look" + suffix, Icon = "tune", IsElementType = true });
        var editor = new BlockListEditorProperty();
        var tab = new Tab { Name = "Content", SortOrder = 1 };
        var tabs = new ContentType().Tabs;
        tabs.Insert(0, tab);
        var pageType = await TypeAsync(new ContentType
        {
            Name = "Promo page " + suffix, Alias = "promoPage" + suffix, Icon = "web", Tabs = tabs,
            ContentProperties =
            [
                new PropertyType
                {
                    Name = "Sections", Alias = "sections", Component = editor.GetType().FullName, ComponentAlias = editor.Alias,
                    TabId = tab.Id, TabAlias = tab.Alias,
                    // Saved before Blocks: one allowed type, which loads as a row
                    Settings = JsonSerializer.Serialize(new { AllowedElementTypeIds = new[] { quote.Id } })
                }
            ]
        });
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/structure/updatecontentype/{pageType.Id}");
            await AdminPage.WaitForLoadedAsync(page);
            await page.GetByRole(AriaRole.Button, new() { Name = "Edit the settings of Sections", Exact = true }).ClickAsync();
            var settings = page.Locator("[data-zauber-panel]").Last;
            await Assertions.Expect(settings.Locator(".zauber-block-type-name")).ToHaveTextAsync([quote.Name!]);

            // Add block type: the picker, the type already listed greyed out; Promo chosen
            await settings.GetByRole(AriaRole.Button, new() { Name = "Add block type", Exact = true }).ClickAsync();
            var picker = page.GetByRole(AriaRole.Dialog, new() { Name = "Choose an element type" });
            await Assertions.Expect(picker.Locator(".zauber-panel-subtitle")).ToHaveTextAsync("For Sections");
            await Assertions.Expect(picker.GetByLabel("Search element types")).ToBeFocusedAsync();
            await Assertions.Expect(picker.Locator(".zauber-picker-status")).ToHaveTextAsync(
                "Greyed-out element types are already in this list.");
            await Assertions.Expect(picker.Locator($".zauber-tree-name[title=\"{quote.Name}\"]"))
                .ToHaveAttributeAsync("data-zauber-tree-off", "true");
            await picker.GetByLabel("Search element types").FillAsync(promo.Name!);
            await picker.Locator(".zauber-picker-result", new() { HasText = promo.Name }).ClickAsync();
            await picker.GetByRole(AriaRole.Button, new() { Name = "Choose", Exact = true }).ClickAsync();
            await Assertions.Expect(picker).ToHaveCountAsync(0);
            await Assertions.Expect(settings.Locator(".zauber-block-type-name")).ToHaveTextAsync([quote.Name!, promo.Name!]);

            // Promo's settings type
            // (a row's drop-down holds every type's name in its list: the row is found by its own name)
            await settings.Locator(".zauber-block-type-row")
                .Filter(new() { Has = page.Locator(".zauber-block-type-name", new() { HasText = promo.Name }) })
                .Locator(".rz-dropdown.zauber-block-type-settings").ClickAsync();
            await page.Locator(".rz-dropdown-item:visible", new() { HasText = look.Name }).ClickAsync();

            // Remove asks first, with a primary Remove and warning lead icon (f10-b-6): Cancel keeps the row, Remove takes it out
            await settings.GetByRole(AriaRole.Button, new() { Name = $"Remove {quote.Name}", Exact = true }).ClickAsync();
            var confirm = page.Locator(".rz-dialog");
            await Assertions.Expect(confirm.Locator(".zauber-dlg-lead .rzi")).ToHaveTextAsync("warning");
            await Assertions.Expect(confirm).ToContainTextAsync($"Remove '{quote.Name}' from this list?");
            await Assertions.Expect(confirm).ToContainTextAsync("Nothing changes until you save these settings.");
            await confirm.GetByRole(AriaRole.Button, new() { Name = "Remove", Exact = true }).ClickAsync();
            await Assertions.Expect(settings.Locator(".zauber-block-type-name")).ToHaveTextAsync([promo.Name!]);

            // The number of blocks and the Add button's label
            await settings.GetByLabel("Minimum", new() { Exact = true }).FillAsync("1");
            await settings.GetByLabel("Maximum", new() { Exact = true }).FillAsync("3");
            await settings.GetByLabel("Add button label", new() { Exact = true }).FillAsync("Add section");
            await settings.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);

            // The type's Save stores them
            await page.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true })
                .ClickAsync();
            BlockListEditorSettingsModel? stored = null;
            for (var i = 0; i < 40 && stored?.Blocks.Count != 1; i++)
            {
                await Task.Delay(250, TestContext.Current.CancellationToken);
                stored = await StoredSettingsAsync(pageType.Id);
            }

            var row = Assert.Single(stored!.Blocks);
            Assert.Equal((promo.Id, look.Id), (row.ElementTypeId, row.SettingsElementTypeId));
            Assert.Equal((1, 3), (stored.MinBlocks, stored.MaxBlocks));
            Assert.Equal("Add section", stored.CreateLabel);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            foreach (var id in new[] { pageType.Id, promo.Id, quote.Id, look.Id })
            {
                await site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IContentService>()
                    .DeleteContentTypeAsync(new DeleteContentTypeParameters { ContentTypeId = id }));
            }
        }
    }

    private Task<ContentType> TypeAsync(ContentType type) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var saved = await sp.GetRequiredService<IContentService>()
                .SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = type });
            return saved.Entity ?? throw new InvalidOperationException(string.Join("; ", saved.Messages.Select(m => m.Message)));
        });

    private Task<BlockListEditorSettingsModel> StoredSettingsAsync(Guid typeId) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var type = await sp.GetRequiredService<IContentService>().GetContentTypeAsync(
                new GetContentTypeParameters { Id = typeId });
            var settings = type!.ContentProperties.Single(p => p.Alias == "sections").Settings;
            return JsonSerializer.Deserialize<BlockListEditorSettingsModel>(settings ?? "{}") ?? new BlockListEditorSettingsModel();
        });
}
