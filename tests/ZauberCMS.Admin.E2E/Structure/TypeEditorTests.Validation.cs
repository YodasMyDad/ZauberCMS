using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Components.Editors;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Admin.E2E.Structure;

/// <summary>
/// R5.19, the type editor's validation (mock-ups types/t35-a, t35-b, t35-d): a refused save's alias clash shows under the
/// property it is about, its tab counts it and is shown, the summary is the form's ("N fields need correcting"), and a
/// type alias another type has shows under the name, the name box in error.
/// </summary>
public partial class TypeEditorTests
{
    [Fact]
    public async Task Alias_clash_shows_on_field_and_tab_count()
    {
        var type = await CreateTypeAsync("Clash type", "clashType", t =>
        {
            AddProperty(t, "Hero image", "heroImage", new TextProperty());
            t.Tabs.Add(new Tab { Name = "Media", SortOrder = 2 });
        });
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);
            var tabs = page.Locator($"{Head} [role=tab]");

            // A new property on Media whose alias follows its name to the one Content's property has (t35-a)
            await tabs.Filter(new() { HasText = "Media" }).ClickAsync();
            await page.Locator($"{Shown} .zauber-empty").GetByRole(AriaRole.Button, new() { Name = "Add property", Exact = true }).ClickAsync();
            await page.Locator(Panel).GetByText("Text box", new() { Exact = true }).First.ClickAsync();
            var added = page.Locator($"{Shown} .zauber-type-prop");
            await Assertions.Expect(added).ToHaveCountAsync(1);
            await added.Locator("input.zauber-type-prop-name").FillAsync("Hero image");
            await Assertions.Expect(added.Locator(".zauber-type-prop-alias")).ToHaveTextAsync("heroImage");

            // Refused: the form's summary, the message under the property, the Media tab counts it, the focus on it
            await tabs.Filter(new() { HasText = "Content" }).ClickAsync();
            await page.Locator("[data-zauber-save]").ClickAsync();
            await Assertions.Expect(page.Locator(".zauber-ws-inner > .zauber-form-errors"))
                .ToContainTextAsync("One field needs correcting before this can be saved.");
            await Assertions.Expect(page.Locator($"{Head} [role=tab][aria-selected=true]")).ToContainTextAsync("Media");
            await Assertions.Expect(tabs.Filter(new() { HasText = "Media" }).Locator(".zauber-field-error-count")).ToHaveTextAsync("1");
            var nameBox = added.Locator("input.zauber-type-prop-name");
            await Assertions.Expect(nameBox).ToHaveAttributeAsync("aria-invalid", "true");
            await Assertions.Expect(added.Locator(".zauber-field-message"))
                .ToContainTextAsync("Two properties on 'Clash type' use the alias 'heroImage'.");
            await Assertions.Expect(nameBox).ToBeFocusedAsync();

            // Its name changed, its alias follows (still new), the message goes; saved
            await nameBox.FillAsync("Hero credit");
            await Assertions.Expect(added.Locator(".zauber-field-message")).ToHaveCountAsync(0);
            await page.Locator("[data-zauber-save]").ClickAsync();
            await WaitForStoredAsync(type.Id, t => t.ContentProperties.Any(p => p.Alias == "heroCredit"));

            // An own property against a composition's (t35-b): the composition is named, under the own property
            await page.Locator($"{Head} .zauber-viewbar [role=radio]").Filter(new() { HasText = "Settings" }).ClickAsync();
            await page.Locator(".zauber-ws-inner .rz-listbox").GetByText("SEO", new() { Exact = true }).ClickAsync();
            await page.Locator($"{Head} .zauber-viewbar [role=radio]").Filter(new() { HasText = "Design" }).ClickAsync();
            await tabs.Filter(new() { HasText = "Content" }).ClickAsync();
            await page.Locator($"{Head} .zauber-ws-tools").GetByRole(AriaRole.Button, new() { Name = "Add property", Exact = true }).ClickAsync();
            await page.Locator(Panel).GetByText("Text box", new() { Exact = true }).First.ClickAsync();
            await Assertions.Expect(page.Locator($"{Shown} .zauber-type-prop:not(.is-inherited)")).ToHaveCountAsync(2);
            var own = page.Locator($"{Shown} .zauber-type-prop:not(.is-inherited)").Last;
            await own.Locator("input.zauber-type-prop-name").FillAsync("Meta title");
            await page.Locator("[data-zauber-save]").ClickAsync();
            await Assertions.Expect(own.Locator(".zauber-field-message"))
                .ToContainTextAsync("'SEO' already has a property with the alias 'metaTitle'. Give this property another alias.");
            await AdminPage.AssertNoErrorAsync(page);

            // A new type whose alias another type has (t35-d): the message under the name, the name box in error
            page.Dialog += (_, dialog) => _ = dialog.AcceptAsync();
            await AdminPage.GotoAsync(page, "/admin/structure/createcontentype");
            await page.Locator(NameBox).WaitForAsync();
            await page.Locator(NameBox).FillAsync("Clash type");
            await page.Locator("[data-zauber-save]").ClickAsync();
            await Assertions.Expect(page.Locator($"{Head} .zauber-ws-message .zauber-field-message"))
                .ToContainTextAsync("Another type already has the alias 'clashType'.");
            await Assertions.Expect(page.Locator(NameBox)).ToHaveAttributeAsync("aria-invalid", "true");
            Assert.EndsWith("/admin/structure/createcontentype", page.Url, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
        }
    }
}
