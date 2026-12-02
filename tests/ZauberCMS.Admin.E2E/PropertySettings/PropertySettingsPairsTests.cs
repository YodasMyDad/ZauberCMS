using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Media.Models;

namespace ZauberCMS.Admin.E2E.PropertySettings;

/// <summary>
/// The after-P5 comparison's (a)s on the editor settings panels lane p5f left open (lane p5g, ZA-1299; `pairs-p5`,
/// mock-ups <c>editor-settings/f10-*</c>), each read from the panel as the browser draws it. Each test makes a type of
/// its own and deletes it, so they run with the tests that change the sample data (TreeDataChangesCollection).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class PropertySettingsPairsTests(AdminSite site)
{
    // The first rows, a middle one and the last (the card's first and last rows have their own padding rules)
    private static readonly int[] RowsRead = [0, 1, 12, 25];

    // f10-a, f10-k: the pickers' vertical lists of choices start on their label's line, a choice every 38px
    [Theory]
    [InlineData("Related pages", "contentPickerSettingsContentTypesLabel")]
    [InlineData("Gallery", "mediaPickerSettingsMediaTypesLabel")]
    public async Task ZA1299_a_picker_s_vertical_choices_start_on_their_label_s_line(string name, string labelId)
    {
        IContentProperty editor = name == "Gallery" ? new MediaPickerProperty() : new ContentPickerProperty();
        object settings = name == "Gallery" ? new MediaPickerSettings() : new ContentPickerSettings();
        await WithPanelAsync((name, editor, settings), false, async (_, panel) =>
        {
            var label = panel.Locator($"#{labelId}");
            var choices = panel.Locator($"[aria-labelledby={labelId}] .rz-checkbox-list .rz-chkbox");
            var first = await BoxAsync(choices.Nth(0));
            var second = await BoxAsync(choices.Nth(1));
            var labelBox = await BoxAsync(label);
            Assert.Equal(labelBox.Y + labelBox.Height / 2, first.Y + first.Height / 2, 1);
            Assert.Equal(38, second.Y - first.Y, 1);
        });
    }

    // f10-d: each colour a 52px swatch in a 3px frame of the divider, 10px apart, its remove cross on a dark disc
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ZA1299_the_colour_theme_s_swatches_are_as_drawn(bool dark)
    {
        var settings = new ColourThemePickerSettings { HexColours = ["#1F3A5F", "#E9DFCF"] };
        await WithPanelAsync(("Accent", new ColourThemePickerProperty(), settings), dark, async (page, panel) =>
        {
            var swatches = panel.Locator(".zauber-swatches .zauber-swatch");
            var first = await BoxAsync(swatches.Nth(0));
            var second = await BoxAsync(swatches.Nth(1));
            Assert.Equal(52, first.Width, 0.5);
            Assert.Equal(52, first.Height, 0.5);
            Assert.Equal(10, second.X - (first.X + first.Width), 0.5);
            var columnStart = await BoxAsync(panel.Locator(".zauber-swatches"));
            Assert.Equal(columnStart.X, first.X, 0.5);

            var frame = await swatches.Nth(0).EvaluateAsync<string[]>(
                "e => { const s = getComputedStyle(e); return [s.borderTopWidth, s.borderTopColor]; }");
            Assert.Equal("3px", frame[0]);
            Assert.Equal(await ResolvedColourAsync(page, "var(--zauber-color-divider)"), frame[1]);

            var disc = swatches.Nth(0).Locator(".zauber-swatch-remove");
            var discBox = await BoxAsync(disc);
            Assert.Equal(24, discBox.Width, 0.5);
            Assert.Equal(24, discBox.Height, 0.5);
            Assert.Equal(await ResolvedColourAsync(page, "var(--rz-base-900)"),
                await disc.EvaluateAsync<string>("e => getComputedStyle(e).backgroundColor"));
        });
    }

    // f10-f: the note's editor on the restyled frame with six tools and a 160px text area; Clear beside the colour box
    [Fact]
    public async Task ZA1299_the_editor_note_s_settings_are_as_drawn()
    {
        var settings = new EditorNotesSettingsModel { Title = "Writing guide", Note = "<p>Short.</p>", BackgroundColor = "#FFF4E0" };
        await WithPanelAsync(("Guide", new EditorNotesProperty(), settings), false, async (_, panel) =>
        {
            var editor = panel.Locator(".rz-html-editor.zauber-note-editor");
            await Assertions.Expect(editor).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("zauber-html-editor"));
            await Assertions.Expect(editor.Locator(".rz-html-editor-toolbar button")).ToHaveCountAsync(6);
            var text = await BoxAsync(editor.Locator(".rz-html-editor-content"));
            Assert.True(text.Height >= 160, "The note's text area is lower than 160px");
            // Its first line a 10px step under the area's top (.z6-he-area), no paragraph margin above it
            Assert.Equal(text.Y + 10, (await BoxAsync(editor.Locator(".rz-html-editor-content p").First)).Y, 1);

            var picker = await BoxAsync(panel.Locator(".zauber-colour > .rz-colorpicker"));
            var clear = await BoxAsync(panel.GetByRole(AriaRole.Button, new() { Name = "Clear", Exact = true }));
            Assert.Equal(picker.Y + picker.Height / 2, clear.Y + clear.Height / 2, 1);
            Assert.Equal(picker.X + picker.Width + 8, clear.X, 1);
        });
    }

    // f10-h: each crop on its own card (surface-alt, a hairline), its alias across the card
    [Fact]
    public async Task ZA1299_each_crop_is_on_its_own_card()
    {
        var settings = new ImageCropperSettings { Crops = [new() { Alias = "card", Width = 640, Height = 400 }, new() { Alias = "hero", Width = 1920, Height = 800 }] };
        await WithPanelAsync(("Hero", new ImageCropperProperty(), settings), false, async (page, panel) =>
        {
            var cards = panel.Locator(".zauber-crop-row");
            await Assertions.Expect(cards).ToHaveCountAsync(2);
            var look = await cards.Nth(0).EvaluateAsync<string[]>(
                "e => { const s = getComputedStyle(e); return [s.borderTopWidth, s.borderTopColor, s.backgroundColor, s.borderTopLeftRadius]; }");
            Assert.Equal(["1px", await ResolvedColourAsync(page, "var(--zauber-color-divider)"),
                await ResolvedColourAsync(page, "var(--zauber-color-surface-alt)"), "6px"], look);
            var first = await BoxAsync(cards.Nth(0));
            var second = await BoxAsync(cards.Nth(1));
            Assert.Equal(10, second.Y - (first.Y + first.Height), 0.5);
            // Add crop: the small text button (f10-h, f10-k)
            var add = panel.GetByRole(AriaRole.Button, new() { Name = "Add crop" });
            await Assertions.Expect(add).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("rz-variant-text"));
            await Assertions.Expect(add).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("rz-button-sm"));
            var alias = await BoxAsync(cards.Nth(0).Locator("input.rz-textbox"));
            var width = await BoxAsync(cards.Nth(0).Locator(".rz-numeric").First);
            Assert.Equal(120, width.Width, 0.5);
            Assert.True(alias.Width > first.Width / 2, $"The alias ({alias.Width}px) does not fill the card ({first.Width}px)");
        });
    }

    // f10-n: the rich text editor's 26 switches on tight rows, under the panel's own line
    [Fact]
    public async Task ZA1299_the_rich_text_settings_rows_are_tight_under_their_own_line()
    {
        await WithPanelAsync(("Standfirst", new RichTextEditorProperty(), new RichTextEditorSettingsModel()), false, async (_, panel) =>
        {
            await Assertions.Expect(panel.Locator(".zauber-settings-info")).ToContainTextAsync(
                "Each switch shows or hides one toolbar button for Standfirst on Pairs settings. 26 buttons, all on by default.");
            var rows = panel.Locator(".zauber-tabcard .zauber-prop");
            await Assertions.Expect(rows).ToHaveCountAsync(26);
            foreach (var index in RowsRead)
            {
                var padding = await rows.Nth(index).EvaluateAsync<string[]>(
                    "e => { const s = getComputedStyle(e); return [s.paddingTop, s.paddingBottom]; }");
                Assert.Equal(["12px", "12px"], padding);
            }
        });
    }

    // f10-*: the settings line bolds the property alone, its type plain ("These settings belong to <b>Score</b> on Pairs
    // settings only.")
    [Fact]
    public async Task ZA1299_the_settings_line_bolds_the_property_alone()
    {
        await WithPanelAsync(("Score", new RatingProperty(), new RatingPropertySettingsModel { AmountOfStars = 5 }), false, async (_, panel) =>
        {
            var line = panel.Locator(".zauber-settings-info");
            await Assertions.Expect(line).ToContainTextAsync("These settings belong to Score on Pairs settings only.");
            await Assertions.Expect(line.Locator("b")).ToHaveTextAsync(["Score"]);
        });
    }

    // f10-q: TinyMCE's API key drop-down 320px, as a choice of a few words
    [Fact]
    public async Task ZA1299_tinymce_s_api_key_drop_down_is_320px()
    {
        await WithPanelAsync(("Sidebar text", new TinyMceProperty(), new TinyMcePropertySettingsModel()), false, async (_, panel) =>
        {
            Assert.Equal(320, (await BoxAsync(panel.Locator(".rz-dropdown").First)).Width, 0.5);
        });
    }

    private async Task WithPanelAsync((string Name, IContentProperty Editor, object? Settings) property, bool dark,
        Func<IPage, ILocator, Task> check)
    {
        var type = await SettingsTypes.MakeAsync(site, "Pairs settings", property);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900, dark: dark);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/structure/updatecontentype/{type.Id}");
            await AdminPage.WaitForLoadedAsync(page);
            await page.GetByRole(AriaRole.Button, new() { Name = $"Edit the settings of {property.Name}", Exact = true }).ClickAsync();
            var panel = page.GetByRole(AriaRole.Dialog, new() { Name = property.Name, Exact = true });
            await Assertions.Expect(panel).ToBeVisibleAsync();
            await AdminPage.WaitForLoadedAsync(page);
            await check(page, panel);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await SettingsTypes.DeleteAsync(site, type.Id);
        }
    }

    private static async Task<LocatorBoundingBoxResult> BoxAsync(ILocator locator) =>
        await locator.BoundingBoxAsync() ?? throw new InvalidOperationException("Not drawn");

    private static Task<string> ResolvedColourAsync(IPage page, string value) =>
        page.EvaluateAsync<string>(
            "v => { const p = document.createElement('i'); p.style.color = v; document.body.append(p); " +
            "const c = getComputedStyle(p).color; p.remove(); return c; }", value);
}
