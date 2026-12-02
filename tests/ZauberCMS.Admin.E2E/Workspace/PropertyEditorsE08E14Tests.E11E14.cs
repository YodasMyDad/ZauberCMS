using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Components.Editors;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Seo.Models;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// E11–E14 (UI redesign R3.17; mock-ups <c>editors/e11</c>–<c>e14</c>): the List and Dictionary managers and the API key
/// picker, the icon picker and its panel, the custom component picker and SEO, each changed in the browser, saved and
/// shown again after a reload. The map is not here: it needs Google, which the test site never reaches.
/// </summary>
public partial class PropertyEditorsE08E14Tests
{
    private static readonly string[] Team = ["Amara Okafor", "Tom Fenwick"];

    [Fact]
    public async Task List_and_dictionary_save_and_reload()
    {
        var made = await EditorTestPage.CreateAsync(site, "E11 lists",
            new EditorTestProperty("Project team", "projectTeam", new ListManagerProperty(),
                Value: JsonSerializer.Serialize(Team)),
            new EditorTestProperty("Project facts", "projectFacts", new DictionaryManagerProperty(),
                Value: JsonSerializer.Serialize(new Dictionary<string, string> { ["Client"] = "Private client" })),
            new EditorTestProperty("Map key", "mapKey", new ApiKeysPickerProperty(), Value: "an-old-rotated-key"));
        IBrowserContext? context = null;
        var passed = false;
        try
        {
            var versionsBefore = await made.VersionCountAsync();
            (context, var page) = await OpenAsync(made);
            var team = page.Locator("[role=group][aria-label='Project team']");
            var facts = page.Locator("[role=group][aria-label='Project facts']");

            // A value already in the list is refused under its box, which keeps it; nothing else changes
            var newValue = team.GetByRole(AriaRole.Textbox, new() { Name = "New value" });
            await newValue.FillAsync("Tom Fenwick");
            await team.GetByRole(AriaRole.Button, new() { Name = "Add", Exact = true }).ClickAsync();
            await Assertions.Expect(team.Locator(".zauber-field-message")).ToContainTextAsync("Tom Fenwick is already in the list");
            await Assertions.Expect(newValue).ToHaveAttributeAsync("aria-invalid", "true");
            await Assertions.Expect(newValue).ToHaveValueAsync("Tom Fenwick");
            await Assertions.Expect(newValue).ToBeFocusedAsync();

            // Typing clears it; Enter adds the value (and does not save the page: counted at the end, once a save it
            // started has long been written)
            await newValue.FillAsync("Priya Hale");
            await Assertions.Expect(team.Locator(".zauber-field-message")).ToHaveCountAsync(0);
            await newValue.PressAsync("Enter");
            await Assertions.Expect(team.Locator("li.zauber-list-row input")).ToHaveCountAsync(3);
            await Assertions.Expect(newValue).ToHaveValueAsync(string.Empty);

            // Remove the first: the focus goes to the next row's Remove
            await team.GetByRole(AriaRole.Button, new() { Name = "Remove Amara Okafor" }).ClickAsync();
            await Assertions.Expect(team.GetByRole(AriaRole.Button, new() { Name = "Remove Tom Fenwick" })).ToBeFocusedAsync();

            // The dictionary: a key already used is refused under the new pair; a new key is added
            var newKey = facts.GetByRole(AriaRole.Textbox, new() { Name = "New key" });
            await newKey.FillAsync("Client");
            await facts.GetByRole(AriaRole.Textbox, new() { Name = "New value" }).FillAsync("Hackney, London");
            await facts.GetByRole(AriaRole.Button, new() { Name = "Add", Exact = true }).ClickAsync();
            await Assertions.Expect(facts.Locator(".zauber-field-message")).ToContainTextAsync("There is already a key named Client");
            await Assertions.Expect(newKey).ToBeFocusedAsync();
            await newKey.FillAsync("Location");
            await newKey.PressAsync("Enter");
            await Assertions.Expect(facts.GetByRole(AriaRole.Textbox, new() { Name = "Value for Location" }))
                .ToHaveValueAsync("Hackney, London");

            // The API key picker keeps a saved key the site has not got, and says so in the warning alert
            var warning = page.Locator("[role=group][aria-label='Map key'] .zauber-alert-warning");
            await Assertions.Expect(warning).ToContainTextAsync("The saved key is not one of the site's keys now");

            // Nothing has saved the page yet: still unsaved, and no toast
            await Assertions.Expect(page.Locator(".zauber-ws-head .zauber-unsaved-status")).ToHaveTextAsync("Unsaved changes");
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast")).ToHaveCountAsync(0);

            await SaveAsync(page);
            Assert.Equal(["Tom Fenwick", "Priya Hale"], JsonSerializer.Deserialize<string[]>((await made.ValueAsync("projectTeam"))!)!);
            Assert.Equal(new Dictionary<string, string> { ["Client"] = "Private client", ["Location"] = "Hackney, London" },
                JsonSerializer.Deserialize<Dictionary<string, string>>((await made.ValueAsync("projectFacts"))!));
            Assert.Equal("an-old-rotated-key", await made.ValueAsync("mapKey"));

            await ReloadAsync(page);
            await Assertions.Expect(team.Locator("li.zauber-list-row input")).ToHaveCountAsync(2);
            await Assertions.Expect(team.Locator("li.zauber-list-row input").Nth(1)).ToHaveValueAsync("Priya Hale");
            await Assertions.Expect(facts.GetByRole(AriaRole.Textbox, new() { Name = "Value for Location" }))
                .ToHaveValueAsync("Hackney, London");
            await Assertions.Expect(warning).ToHaveCountAsync(1);
            await AdminPage.AssertNoErrorAsync(page);

            // Neither Enter saved the page (ZA-989): every save writes a version, and the one written is the footer's
            // Save. Counted after the reload, long after a save either Enter started would have been written (counting
            // the toasts as the row was drawn could not see one)
            Assert.Equal(versionsBefore + 1, await made.VersionCountAsync());
            passed = true;
        }
        finally
        {
            await FinishAsync(made, context, passed);
        }
    }

    [Fact]
    public async Task Icon_picker_saves_and_reloads()
    {
        var made = await EditorTestPage.CreateAsync(site, "E12 icon",
            new EditorTestProperty("Card icon", "cardIcon", new MaterialIconsPickerProperty()));
        IBrowserContext? context = null;
        var passed = false;
        try
        {
            (context, var page) = await OpenAsync(made);
            var row = page.Locator("[role=group][aria-label='Card icon']");

            // Nothing chosen: the button says what it does; it opens the icon panel
            await row.GetByRole(AriaRole.Button, new() { Name = "Choose an icon" }).ClickAsync();
            var panel = page.Locator("[data-zauber-panel]");
            await Assertions.Expect(panel).ToHaveCountAsync(1);
            await panel.GetByRole(AriaRole.Textbox, new() { Name = "Search icons" }).FillAsync("architecture");
            await panel.Locator(".zauber-icon-grid button", new() { HasText = "architecture" }).First.ClickAsync();
            await Assertions.Expect(panel).ToHaveCountAsync(0);

            // One button that shows the icon, named by it
            var chosen = row.GetByRole(AriaRole.Button, new() { Name = "Choose an icon. Current icon: architecture" });
            await Assertions.Expect(chosen).ToHaveCountAsync(1);

            await SaveAsync(page);
            Assert.Equal("architecture", await made.ValueAsync("cardIcon"));

            await ReloadAsync(page);
            await Assertions.Expect(chosen).ToHaveCountAsync(1);
            await Assertions.Expect(row.Locator(".zauber-icon-pick-name")).ToHaveTextAsync("architecture");

            // The panel closes with Close and changes nothing
            await chosen.ClickAsync();
            await Assertions.Expect(panel).ToHaveCountAsync(1);
            await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Close" }).ClickAsync();
            await Assertions.Expect(panel).ToHaveCountAsync(0);
            await Assertions.Expect(chosen).ToHaveCountAsync(1);
            await AdminPage.AssertNoErrorAsync(page);
            passed = true;
        }
        finally
        {
            await FinishAsync(made, context, passed);
        }
    }

    [Fact]
    public async Task Component_picker_saves_and_reloads()
    {
        var made = await EditorTestPage.CreateAsync(site, "E13 components",
            new EditorTestProperty("Sidebar", "sidebar", new CustomComponentPicker()));
        IBrowserContext? context = null;
        var passed = false;
        try
        {
            (context, var page) = await OpenAsync(made);
            var row = page.Locator("[role=group][aria-label='Sidebar']");

            // The site's components by name (this test assembly's, E2ESidebarContactForm and E2ESidebarOfficeMap)
            await row.Locator(".rz-dropdown").ClickAsync();
            var option = page.Locator(".rz-popup li", new() { HasText = "Office map (E2E)" });
            await option.ClickAsync();
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(row.Locator(".rz-chip-text")).ToHaveTextAsync("Office map (E2E)");

            await SaveAsync(page);
            Assert.Equal([typeof(E2ESidebarOfficeMap).FullName],
                JsonSerializer.Deserialize<string[]>((await made.ValueAsync("sidebar"))!)!);

            await ReloadAsync(page);
            await Assertions.Expect(row.Locator(".rz-chip-text")).ToHaveTextAsync("Office map (E2E)");
            await AdminPage.AssertNoErrorAsync(page);
            passed = true;
        }
        finally
        {
            await FinishAsync(made, context, passed);
        }
    }

    [Fact]
    public async Task Seo_saves_and_reloads()
    {
        var made = await EditorTestPage.CreateAsync(site, "E13 SEO",
            new EditorTestProperty("SEO", "seo", new SeoProperty()));
        IBrowserContext? context = null;
        var passed = false;
        try
        {
            (context, var page) = await OpenAsync(made);
            var seo = page.Locator("[role=group][aria-label='SEO']");

            // A full-width row: the property's name above SEO's own tabs and the editor across the card, as every
            // full-width row (Umbraco's label on top; ZA-942, RV-256), not e13-a's row with no label
            var row = page.Locator(".zauber-prop.is-full", new() { Has = seo });
            await Assertions.Expect(row.Locator(":scope > div").First).ToHaveClassAsync("zauber-prop-label");
            await Assertions.Expect(row.Locator(":scope > .zauber-prop-label .zauber-label")).ToHaveTextAsync("SEO");
            await Assertions.Expect(row.Locator(":scope > .zauber-prop-editor .rz-tabview-top")).ToHaveCountAsync(1);

            // Tabs on top; a long title and a long description are warnings, and both are taken as typed
            await Assertions.Expect(seo.Locator(".rz-tabview-top")).ToHaveCountAsync(1);
            const string title = "Retrofit first: a Victorian terrace in Hackney | Fenwick Hale";
            var description = string.Concat(Enumerable.Repeat("A damp terrace made warm. ", 7)).Trim();
            await seo.GetByLabel("Page title").FillAsync(title);
            await seo.GetByLabel("Meta description").FillAsync(description);
            await seo.GetByLabel("Meta description").BlurAsync();
            await Assertions.Expect(seo.Locator(".zauber-alert-warning")).ToHaveCountAsync(2);
            await Assertions.Expect(seo.Locator(".zauber-alert-warning").First).ToContainTextAsync("Page title is 61 characters");
            await Assertions.Expect(seo.Locator(".zauber-alert-warning").Last)
                .ToContainTextAsync($"Meta description is {description.Length} characters");

            // The Sitemap tab: exclude the page
            await seo.GetByRole(AriaRole.Tab, new() { Name = "Sitemap" }).ClickAsync();
            // The switch whose input is Exclude's: until the tab has changed, the Fields tab's switch is the one there
            var exclude = seo.GetByRole(AriaRole.Switch, new() { Name = "Exclude from sitemap" });
            await seo.Locator(".rz-switch", new() { Has = page.GetByRole(AriaRole.Switch, new() { Name = "Exclude from sitemap" }) })
                .ClickAsync();
            await Assertions.Expect(exclude).ToBeCheckedAsync();

            await SaveAsync(page);
            var meta = JsonSerializer.Deserialize<Meta>((await made.ValueAsync("seo"))!)!;
            Assert.Equal(title, meta.PageTitle);
            Assert.Equal(description, meta.MetaDescription);
            Assert.True(description.Length > 160);
            Assert.True(meta.ExcludeFromSitemap);

            await ReloadAsync(page);
            await Assertions.Expect(seo.GetByLabel("Page title")).ToHaveValueAsync(title);
            await Assertions.Expect(seo.GetByLabel("Meta description")).ToHaveValueAsync(description);
            await seo.GetByRole(AriaRole.Tab, new() { Name = "Sitemap" }).ClickAsync();
            await Assertions.Expect(seo.GetByRole(AriaRole.Switch, new() { Name = "Exclude from sitemap" })).ToBeCheckedAsync();
            await AdminPage.AssertNoErrorAsync(page);
            passed = true;
        }
        finally
        {
            await FinishAsync(made, context, passed);
        }
    }
}

/// <summary>A component an editor can pick in the E2E site (<see cref="PropertyEditorsE08E14Tests"/>): discovered in this assembly.</summary>
public sealed class E2ESidebarContactForm : ComponentBase, ICustomContentComponent
{
    public string Name => "Contact form (E2E)";

    [Parameter] public Guid ContentId { get; set; }
}

/// <summary>A component an editor can pick in the E2E site (<see cref="PropertyEditorsE08E14Tests"/>): discovered in this assembly.</summary>
public sealed class E2ESidebarOfficeMap : ComponentBase, ICustomContentComponent
{
    public string Name => "Office map (E2E)";

    [Parameter] public Guid ContentId { get; set; }
}
