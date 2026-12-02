using System.Text.Json;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Media.Models;

namespace ZauberCMS.Admin.E2E.PropertySettings;

/// <summary>
/// A property's settings panel (UI redesign R5.5; mock-ups <c>editor-settings/f10-*</c>), end to end, one case per
/// editor that has settings: the panel opened from the property's row in the type editor names the property, says
/// "&lt;editor&gt; settings" under it and shows the editor's chip with its full alias; one setting is changed the way a
/// person changes it, the panel's Save closes it, the type's Save stores it, and the type as stored has it. Each case
/// makes its own content type and deletes it, so the tests run with those that change the sample data
/// (TreeDataChangesCollection).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class PropertySettingsTests(AdminSite site)
{
    public static TheoryData<string> Editors => new(Cases.Keys.Order(StringComparer.Ordinal));

    [Theory]
    [MemberData(nameof(Editors))]
    public async Task Every_editor_settings_form_saves(string editor)
    {
        var test = Cases[editor];
        var name = "Setting " + Guid.NewGuid().ToString("N")[..6];
        var type = await SettingsTypes.MakeAsync(site, "Settings " + editor, (name, test.Editor, test.Settings));
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/structure/updatecontentype/{type.Id}");
            await AdminPage.WaitForLoadedAsync(page);

            await page.GetByRole(AriaRole.Button, new() { Name = $"Edit the settings of {name}", Exact = true }).ClickAsync();
            var panel = page.GetByRole(AriaRole.Dialog, new() { Name = name, Exact = true });
            await Assertions.Expect(panel).ToBeVisibleAsync();
            await Assertions.Expect(panel).ToContainTextAsync($"{test.Editor.Name} settings");
            await Assertions.Expect(panel.Locator(".zauber-editor-chip")).ToContainTextAsync(test.Editor.Alias);
            // The type editor names the type the property is on (S4); the rich text editor's switches say what they do
            // (f10-n; ZA-1299)
            await Assertions.Expect(panel.Locator(".zauber-settings-info")).ToContainTextAsync(editor == "RadzenRte"
                ? $"Each switch shows or hides one toolbar button for {name} on Settings {editor}. 26 buttons, all on by default."
                : $"These settings belong to {name} on Settings {editor} only.");

            await test.Change(page, panel);
            await panel.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
            await Assertions.Expect(panel).ToHaveCountAsync(0);

            // The type's own Save stores the property's settings
            await page.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
            string? stored = null;
            for (var tries = 0; tries < 50; tries++)
            {
                stored = (await SettingsTypes.GetAsync(site, type.Id))?.ContentProperties.Single().Settings;
                if (test.Saved(stored))
                {
                    break;
                }

                await Task.Delay(200, TestContext.Current.CancellationToken);
            }

            Assert.True(test.Saved(stored), $"{editor}: the stored settings are {stored}");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await SettingsTypes.DeleteAsync(site, type.Id);
        }
    }

    // The keyboard pass (guide §14.2): Enter on the row's Settings opens the panel with the focus in it; Tab reaches the
    // field, Enter in it saves and closes, and the focus goes back to Settings; Escape closes an untouched panel at
    // once and asks first after an edit
    [Fact]
    public async Task Settings_panel_works_by_keyboard()
    {
        var name = "Keys " + Guid.NewGuid().ToString("N")[..6];
        var type = await SettingsTypes.MakeAsync(site, "Settings keys", (name, new TextProperty(), new TextContentSettingsModel { MaxLength = 60 }));
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/structure/updatecontentype/{type.Id}");
            await AdminPage.WaitForLoadedAsync(page);
            var settings = page.GetByRole(AriaRole.Button, new() { Name = $"Edit the settings of {name}", Exact = true });
            var panel = page.GetByRole(AriaRole.Dialog, new() { Name = name, Exact = true });
            var maxLength = panel.GetByRole(AriaRole.Spinbutton, new() { Name = "Max length", Exact = true });

            await settings.FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(panel).ToBeVisibleAsync();
            await page.WaitForFunctionAsync("() => document.activeElement?.closest('[data-zauber-panel]') != null");
            for (var tab = 0; tab < 8 && !await maxLength.EvaluateAsync<bool>("e => e === document.activeElement"); tab++)
            {
                await page.Keyboard.PressAsync("Tab");
            }

            await Assertions.Expect(maxLength).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Control+A");
            await page.Keyboard.TypeAsync("80");
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(panel).ToHaveCountAsync(0);
            await Assertions.Expect(settings).ToBeFocusedAsync();

            // Untouched, Escape closes at once
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(panel).ToBeVisibleAsync();
            await page.WaitForFunctionAsync("() => document.activeElement?.closest('[data-zauber-panel]') != null");
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(panel).ToHaveCountAsync(0);

            // After an edit, Escape asks first; Discard closes it and the edit goes (the 80 saved before stays)
            await settings.FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(maxLength).ToHaveValueAsync("80");
            await maxLength.FillAsync("90");
            await maxLength.PressAsync("Tab");
            await page.Keyboard.PressAsync("Escape");
            var confirm = page.Locator(".rz-dialog");
            await Assertions.Expect(confirm).ToContainTextAsync("Discard unsaved changes?");
            await confirm.GetByRole(AriaRole.Button, new() { Name = "Discard", Exact = true }).ClickAsync();
            await Assertions.Expect(panel).ToHaveCountAsync(0);
            await settings.ClickAsync();
            await Assertions.Expect(maxLength).ToHaveValueAsync("80");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await SettingsTypes.DeleteAsync(site, type.Id);
        }
    }

    private sealed record Case(IContentProperty Editor, object? Settings, Func<IPage, ILocator, Task> Change, Func<string?, bool> Saved);

    private static readonly Dictionary<string, Case> Cases = new(StringComparer.Ordinal)
    {
        ["TextBox"] = new(new TextProperty(), new TextContentSettingsModel(), (_, p) => Number(p, "Max length", "42"),
            s => Read<TextContentSettingsModel>(s)?.MaxLength == 42),
        ["TextArea"] = new(new TextAreaProperty(), new TextContentSettingsModel(), (_, p) => Number(p, "Max length", "160"),
            s => Read<TextContentSettingsModel>(s)?.MaxLength == 160),
        ["Numeric"] = new(new NumericProperty(), new NumericPropertySettingsModel(), (_, p) => Number(p, "Min", "5"),
            s => Read<NumericPropertySettingsModel>(s)?.Min == 5),
        ["Rating"] = new(new RatingProperty(), new RatingPropertySettingsModel { AmountOfStars = 5 }, (_, p) => Number(p, "Amount of stars", "7"),
            s => Read<RatingPropertySettingsModel>(s)?.AmountOfStars == 7),
        ["GoogleMap"] = new(new GoogleMapsProperty(), new GoogleMapsSettingsModel(), (_, p) => Number(p, "Zoom level", "9"),
            s => Read<GoogleMapsSettingsModel>(s)?.ZoomLevel == 9),
        ["CodeEditor"] = new(new CodeEditorProperty(), new CodeEditorPropertySettingsModel(), (_, p) => Number(p, "Editor height", "320"),
            s => Read<CodeEditorPropertySettingsModel>(s)?.Height == 320),
        ["DatePicker"] = new(new DatePickerProperty(), new DatePickerPropertySettingsModel(), (page, p) => Switch(page, p, "Show time only"),
            s => Read<DatePickerPropertySettingsModel>(s)?.ShowTimeOnly == true),
        ["ZauberRte"] = new(new ZauberCMSEditorProperty(), new ZauberCMSEditorSettingsModel(), (page, p) => Switch(page, p, "Allow Base64 upload"),
            s => Read<ZauberCMSEditorSettingsModel>(s)?.AllowBase64ImageUpload == true),
        ["RadzenRte"] = new(new RichTextEditorProperty(), new RichTextEditorSettingsModel(), (page, p) => Switch(page, p, "Images"),
            s => Read<RichTextEditorSettingsModel>(s)?.AllowImages == false),
        ["TinyMce"] = new(new TinyMceProperty(), new TinyMcePropertySettingsModel(), (page, p) => Switch(page, p, "Show menu bar"),
            s => Read<TinyMcePropertySettingsModel>(s)?.ShowMenuBar == false),
        ["ContentPicker"] = new(new ContentPickerProperty(), new ContentPickerSettings(), (page, p) => Switch(page, p, "Root content only"),
            s => Read<ContentPickerSettings>(s)?.OnlyRootContent == true),
        ["MediaPicker"] = new(new MediaPickerProperty(), new MediaPickerSettings(), (page, p) => Switch(page, p, "Focal point per item"),
            s => Read<MediaPickerSettings>(s)?.EnableLocalFocalPoint == true),
        ["ImageCropper"] = new(new ImageCropperProperty(), new ImageCropperSettings(), async (_, p) =>
            {
                await p.GetByRole(AriaRole.Button, new() { Name = "Add crop" }).ClickAsync();
                await p.GetByRole(AriaRole.Textbox, new() { Name = "Alias" }).FillAsync("card");
            },
            s => Read<ImageCropperSettings>(s)?.Crops.SingleOrDefault()?.Alias == "card"),
        ["ColourThemePicker"] = new(new ColourThemePickerProperty(), new ColourThemePickerSettings { HexColours = ["#1F3A5F", "#C8553D"] },
            (_, p) => p.GetByRole(AriaRole.Button, new() { Name = "Remove #1F3A5F" }).ClickAsync(),
            s => Read<ColourThemePickerSettings>(s)?.HexColours.SequenceEqual(["#C8553D"]) == true),
        ["EditorNotes"] = new(new EditorNotesProperty(), new EditorNotesSettingsModel(),
            (_, p) => p.GetByRole(AriaRole.Textbox, new() { Name = "Title", Exact = true }).FillAsync("Read me first"),
            s => Read<EditorNotesSettingsModel>(s)?.Title == "Read me first"),
        ["Tags"] = new(new TagsProperty(), new TagPropertySettingsModel(), (page, p) => Switch(page, p, "Allow tag editing"),
            s => Read<TagPropertySettingsModel>(s)?.AllowTagEditing == true),
        ["CheckboxList"] = new(new CheckboxListProperty(), new ListPropertySettingsModel(), async (_, p) =>
            {
                // Settings, then the Data view's items: a new one typed and added
                await Number(p, "Amount allowed", "3");
                await p.GetByRole(AriaRole.Tab, new() { Name = "Data" }).ClickAsync();
                await p.GetByRole(AriaRole.Textbox, new() { Name = "New name" }).FillAsync("Red");
                await p.GetByRole(AriaRole.Textbox, new() { Name = "New value" }).FillAsync("red");
                await p.GetByRole(AriaRole.Button, new() { Name = "Add item" }).ClickAsync();
                await Assertions.Expect(p.GetByRole(AriaRole.Textbox, new() { Name = "Value of Red" })).ToHaveValueAsync("red");
            },
            s => Read<ListPropertySettingsModel>(s) is { MaxAmount: 3 } list && list.Items.Single() is { Name: "Red", Value: "red" }),
        ["DropdownList"] = new(new DropdownListProperty(), new ListPropertySettingsModel(), (_, p) => Number(p, "Amount allowed", "2"),
            s => Read<ListPropertySettingsModel>(s)?.MaxAmount == 2),
        ["RadioButtonList"] = new(new RadioButtonListProperty(), new ListPropertySettingsModel(), (_, p) => Number(p, "Amount allowed", "1"),
            s => Read<ListPropertySettingsModel>(s)?.MaxAmount == 1),
        // The block list's f10-b form (R4.10c) on the pattern: its stylesheets (the types, the number of blocks and the
        // Add label are BlockLists.PropertySettingsTests')
        ["BlockList"] = new(new BlockListEditorProperty(), new BlockListEditorSettingsModel(), async (_, p) =>
            {
                var box = p.GetByRole(AriaRole.Textbox, new() { Name = "New value", Exact = true });
                await box.FillAsync("/css/blocks.css");
                await box.PressAsync("Enter");
                await Assertions.Expect(p.GetByRole(AriaRole.Textbox, new() { Name = "Value", Exact = true })).ToHaveValueAsync("/css/blocks.css");
            },
            s => Read<BlockListEditorSettingsModel>(s)?.Stylesheets.SequenceEqual(["/css/blocks.css"]) == true)
    };

    private static async Task Number(ILocator panel, string name, string value)
    {
        var box = panel.GetByRole(AriaRole.Spinbutton, new() { Name = name, Exact = true });
        await box.FillAsync(value);
        await box.PressAsync("Tab");
    }

    private static async Task Switch(IPage page, ILocator panel, string name)
    {
        var input = page.GetByRole(AriaRole.Switch, new() { Name = name, Exact = true });
        var before = await panel.GetByRole(AriaRole.Switch, new() { Name = name, Exact = true }).GetAttributeAsync("aria-checked");
        await panel.Locator(".rz-switch", new() { Has = input }).ClickAsync();
        await Assertions.Expect(panel.GetByRole(AriaRole.Switch, new() { Name = name, Exact = true }))
            .ToHaveAttributeAsync("aria-checked", before == "true" ? "false" : "true");
    }

    private static T? Read<T>(string? json) where T : class =>
        string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<T>(json);
}
