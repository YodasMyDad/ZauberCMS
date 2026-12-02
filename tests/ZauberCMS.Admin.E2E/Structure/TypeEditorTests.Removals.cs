using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Components.Editors;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Admin.E2E.Structure;

/// <summary>
/// R5.17, removal warnings (mock-ups types/t39-b, t39-d, t34-a): a composition taken off, a tab with properties deleted,
/// each asks first with RB.5's count of what saving deletes; Is element type is read only, with why, while the type is
/// in use (the service refuses the flip too).
/// </summary>
public partial class TypeEditorTests
{
    [Fact]
    public async Task Removing_composition_warns_with_counts_then_deletes_values()
    {
        var seo = await TypeByAliasAsync("seo");
        var type = await CreateTypeAsync("With SEO", "withSeo", t => t.CompositionIds = [seo.Id]);
        Guid? pageId = null;
        try
        {
            var metaTitle = seo.ContentProperties.First(p => p.Alias == "metaTitle");
            pageId = await PageWithValueAsync(type, "With SEO page", "metaTitle", "Hello", metaTitle.Id);
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);
            await page.Locator($"{Head} .zauber-viewbar [role=radio]").Filter(new() { HasText = "Settings" }).ClickAsync();
            var seoOption = page.Locator(".zauber-ws-inner .rz-listbox").GetByText("SEO", new() { Exact = true });

            // Unticked: the confirm names it, counts the value, says the composition stays; Cancel ticks it again
            await seoOption.ClickAsync();
            var confirm = page.Locator(Confirm);
            await Assertions.Expect(confirm.Locator(".zauber-dlg-head")).ToContainTextAsync("Remove SEO from With SEO?");
            await Assertions.Expect(confirm.Locator(".zauber-type-impact li span")).ToHaveTextAsync(["1 value, on 1 page"]);
            await Assertions.Expect(confirm).ToContainTextAsync("The SEO composition itself stays.");
            await confirm.GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();
            await Assertions.Expect(confirm).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".zauber-ws-inner .rz-listbox [aria-selected=true]")).ToContainTextAsync(["SEO"]);

            // Removed and saved: the composition is off the type and the page's value of it is gone
            await seoOption.ClickAsync();
            await confirm.GetByRole(AriaRole.Button, new() { Name = "Remove", Exact = true }).ClickAsync();
            await page.Locator("[data-zauber-save]").ClickAsync();
            await WaitForStoredAsync(type.Id, t => t.CompositionIds.Count == 0);
            var stored = await site.Data.GetPageAsync(pageId.Value);
            Assert.DoesNotContain(stored!.PropertyData, v => v.Alias == "metaTitle");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            if (pageId is { } id)
            {
                await site.Data.DeletePageAsync(id);
            }

            await DeleteTypeAsync(type.Id);
        }
    }

    [Fact]
    public async Task Element_type_flip_refused_when_in_use()
    {
        var used = await CreateTypeAsync("Flip used", "flipUsed", t => AddProperty(t, "Title", "title", new TextProperty()));
        var free = await CreateTypeAsync("Flip free", "flipFree");
        Guid? pageId = null;
        try
        {
            pageId = await PageWithValueAsync(used, "Flip used page", "title", "Hi");
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();

            // In use: the value to read and why (t34-a), no switch
            await OpenAsync(page, used.Id);
            await page.Locator($"{Head} .zauber-viewbar [role=radio]").Filter(new() { HasText = "Settings" }).ClickAsync();
            var value = page.Locator("#contentTypeIsElementType");
            await Assertions.Expect(value).ToHaveTextAsync("Off");
            await Assertions.Expect(value).ToHaveAttributeAsync("aria-readonly", "true");
            await Assertions.Expect(page.Locator(".zauber-type-why"))
                .ToHaveTextAsync("Flip used is used by one page, so it can't become an element type.");
            await Assertions.Expect(page.Locator(".zauber-ws-inner .rz-switch input[name=contentTypeIsElementType]")).ToHaveCountAsync(0);

            // ZA-1064: saved elsewhere, the page shows the stored type again, on Settings, still locked
            await site.Data.AsAdministratorAsync(async sp =>
            {
                var content = sp.GetRequiredService<IContentService>();
                var stored = (await content.GetContentTypeAsync(new GetContentTypeParameters { Id = used.Id }))!;
                stored.Name = "Flip used again";
                var saved = await content.SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = stored });
                Assert.True(saved.Success);
                // As the type page's own save tells every open page
                await sp.GetRequiredService<ZauberCMS.Core.Shared.AppState>().NotifyContentTypeSaved(saved.Entity, "someone");
                return true;
            });
            await Assertions.Expect(page.Locator(NameBox)).ToHaveValueAsync("Flip used again");
            await Assertions.Expect(page.Locator(".zauber-type-why"))
                .ToHaveTextAsync("Flip used again is used by one page, so it can't become an element type.");

            // Not in use: the switch
            await OpenAsync(page, free.Id);
            await page.Locator($"{Head} .zauber-viewbar [role=radio]").Filter(new() { HasText = "Settings" }).ClickAsync();
            await Assertions.Expect(page.Locator(".zauber-type-why")).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".zauber-ws-inner .rz-switch")).ToHaveCountAsync(1);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            if (pageId is { } id)
            {
                await site.Data.DeletePageAsync(id);
            }

            await DeleteTypeAsync(used.Id);
            await DeleteTypeAsync(free.Id);
        }
    }

    [Fact]
    public async Task Delete_tab_with_properties_warns_with_counts()
    {
        var type = await CreateTypeAsync("Tab delete", "tabDelete", t =>
        {
            AddProperty(t, "Title", "title", new TextProperty());
            var display = new Tab { Name = "Display", SortOrder = 2 };
            t.Tabs.Add(display);
            t.ContentProperties.Add(new PropertyType
            {
                Name = "Featured", Alias = "featured", Component = typeof(SwitchProperty).FullName,
                ComponentAlias = new SwitchProperty().Alias, TabId = display.Id, TabAlias = display.Alias, SortOrder = 1
            });
        });
        Guid? pageId = null;
        try
        {
            pageId = await PageWithValueAsync(type, "Tab delete page", "featured", "True");
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);

            // Edit tab on Display: Delete tab at the footer's start (t04-c) opens the counted confirm (t39-d)
            await page.Locator($"{Head} [role=tab]").Filter(new() { HasText = "Display" }).ClickAsync();
            await page.Locator($"{Head} .zauber-ws-tools").GetByRole(AriaRole.Button, new() { Name = "Edit tab", Exact = true }).ClickAsync();
            var panel = page.Locator(Panel);
            await panel.Locator(".zauber-footer-actions-start").GetByRole(AriaRole.Button, new() { Name = "Delete tab" }).ClickAsync();
            var confirm = page.Locator(Confirm);
            await Assertions.Expect(confirm.Locator(".zauber-dlg-head")).ToContainTextAsync("Delete the Display tab?");
            await Assertions.Expect(confirm).ToContainTextAsync(
                "The Display tab holds one property: Featured. It is deleted with the tab. When you save Tab delete, these are deleted:");
            await Assertions.Expect(confirm.Locator(".zauber-type-impact li span")).ToHaveTextAsync(["1 value, on 1 page"]);
            await Assertions.Expect(confirm.GetByRole(AriaRole.Button, new() { Name = "Cancel" })).ToBeFocusedAsync();

            // Deleted: the panel closes, the tab and its property are gone; saved, they are gone from the type
            await confirm.GetByRole(AriaRole.Button, new() { Name = "Delete", Exact = true }).ClickAsync();
            await Assertions.Expect(panel).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator($"{Head} [role=tab]")).ToHaveCountAsync(1);
            await page.Locator("[data-zauber-save]").ClickAsync();
            await WaitForStoredAsync(type.Id, t => t.Tabs.All(x => x.Name != "Display") && t.ContentProperties.All(p => p.Alias != "featured"));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            if (pageId is { } id)
            {
                await site.Data.DeletePageAsync(id);
            }

            await DeleteTypeAsync(type.Id);
        }
    }

    private Task<ContentType> TypeByAliasAsync(string alias) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var types = await sp.GetRequiredService<IContentService>().QueryContentTypesAsync(new QueryContentTypesParameters
                { AmountPerPage = 1000, IncludeCompositions = true, IncludeElementTypes = true });
            return types.Items.First(t => t.Alias == alias);
        });

    // A published page of the type under Legal, with a value for a composition's property
    private async Task<Guid> PageWithValueAsync(ContentType type, string name, string alias, string value, Guid propertyId)
    {
        await site.Data.AllowUnderLegalAsync(type.Id);
        return await site.Data.AsAdministratorAsync(async sp =>
        {
            var item = new ContentItem
            {
                Name = name, ContentTypeId = type.Id, ContentTypeAlias = type.Alias, ParentId = site.Data.LegalId,
                Published = true
            };
            item.PropertyData.Add(new ContentPropertyValue
                { ContentId = item.Id, Alias = alias, ContentTypePropertyId = propertyId, Value = value });
            var result = await sp.GetRequiredService<IContentService>().SaveContentAsync(new SaveContentParameters { Content = item, Blocks = [] });
            Assert.True(result.Success, string.Join("; ", result.Messages.Select(m => m.Message)));
            return result.Entity!.Id;
        });
    }
}
