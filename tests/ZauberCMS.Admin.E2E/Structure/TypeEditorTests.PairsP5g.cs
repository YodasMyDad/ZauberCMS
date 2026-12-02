using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Components.Editors;

namespace ZauberCMS.Admin.E2E.Structure;

/// <summary>
/// The after-P5 comparison's (a)s lane p5f left open (lane p5g, ZA-1299; `pairs-p5`): the type page's and its panels',
/// each read from the page as the browser draws it.
/// </summary>
public partial class TypeEditorTests
{
    // t02-b: the editor picker's search draws no clear "×" of the browser's own (ZA-1017's rule reached Radzen's boxes only)
    [Fact]
    public async Task ZA1299_the_editor_picker_s_search_draws_no_clear_button_of_the_browser_s()
    {
        var type = await CreateTypeAsync("Pairs search", "pairsSearch");
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);
            await page.Locator($"{Head} .zauber-ws-tools").GetByRole(AriaRole.Button, new() { Name = "Add property", Exact = true }).ClickAsync();
            var search = page.Locator(Panel).GetByRole(AriaRole.Searchbox);
            await search.FillAsync("picker");
            await Assertions.Expect(search).ToBeFocusedAsync();
            var box = page.Locator(Panel).Locator(".zauber-item-chooser-search");

            // The box as drawn, then with any browser's clear button taken away: the same pixels
            var drawn = await box.ScreenshotAsync();
            await page.AddStyleTagAsync(new() { Content = "input::-webkit-search-cancel-button { appearance: none; display: none; }" });
            var without = await box.ScreenshotAsync();
            Assert.True(drawn.AsSpan().SequenceEqual(without), "The search box draws the browser's own clear button");
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
        }
    }

    // t10-a, t10-b: at 390 a property's description box is 54px high as wider; the picker's tiles 32px, its rows 56px
    [Fact]
    public async Task ZA1299_at_390_the_description_box_and_the_editor_picker_are_as_drawn()
    {
        var type = await CreateTypeAsync("Pairs narrow", "pairsNarrow", t => AddProperty(t, "Title", "title", new TextProperty()));
        try
        {
            await using var context = await site.NewContextAsync(390, 844);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);
            var description = PropertyRow(page, "title").Locator("textarea.zauber-type-prop-description");
            Assert.Equal(54, await HeightAsync(description));

            await page.Locator($"{Head} .zauber-ws-tools").GetByRole(AriaRole.Button, new() { Name = "Add property", Exact = true }).ClickAsync();
            var item = page.Locator(Panel).Locator(".zauber-item-chooser-item").First;
            await item.WaitForAsync();
            Assert.Equal(32, await HeightAsync(item.Locator(".zauber-item-chooser-tile")));
            Assert.Equal(56, await HeightAsync(item));
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
        }
    }

    // t35-d: the alias another type has is said under the alias, in the name's column, not as a row across the band
    [Fact]
    public async Task ZA1299_the_alias_taken_message_sits_under_the_alias_in_the_name_s_column()
    {
        var taken = await CreateTypeAsync("Pairs taken", "pairsTaken");
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/structure/createcontentype");
            await page.Locator(NameBox).WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
            await page.Locator(NameBox).FillAsync("Pairs taken");
            await page.Locator("[data-zauber-save]").ClickAsync();

            var message = page.Locator($"{Head} .zauber-ws-name .zauber-ws-sub > .zauber-field-message");
            await Assertions.Expect(message).ToContainTextAsync("Another type already has the alias 'pairsTaken'.");
            // Read at once, once the band has settled: the message starts where the alias does (the name box reaches 8px
            // further out, its text in line), its top the band's 2px gap and a 4px step under the alias's line, as t35-d
            // draws it (.ztb-head-err)
            const string Place = "sub => { const r = s => sub.querySelector(s).getBoundingClientRect(); " +
                "const meta = r('.zauber-ws-meta'), m = r(':scope > .zauber-field-message'); " +
                "return [meta.left, m.left, meta.bottom, m.top]; }";
            var sub = page.Locator($"{Head} .zauber-ws-name .zauber-ws-sub");
            double[] place = [];
            for (var tries = 0; tries < 20; tries++)
            {
                place = await sub.EvaluateAsync<double[]>(Place);
                if (Math.Abs(place[3] - (place[2] + 6)) < 1)
                {
                    break;
                }

                await page.WaitForTimeoutAsync(100);
            }

            Assert.Equal(place[0], place[1], 1);
            Assert.Equal(place[2] + 6, place[3], 1);

            // ZA-1525 (t35-d): the name box keeps its container's width instead of growing 8px past it via
            // .zauber-name-field's flex-grow: 1 into the -8px margin-inline-start; its text still aligns with the alias
            var widths = await sub.EvaluateAsync<double[]>(
                "sub => { const box = sub.querySelector('.zauber-ws-name-box').getBoundingClientRect(); " +
                "const input = sub.querySelector('input.zauber-name-input').getBoundingClientRect(); " +
                "return [box.width, input.width, box.left - input.left]; }");
            Assert.Equal(widths[0], widths[1], 1);
            Assert.Equal(8, widths[2], 1);
        }
        finally
        {
            await DeleteTypeAsync(taken.Id);
        }
    }

    // t08-a: a composition's row says "Sort order" beside its stepper
    [Fact]
    public async Task ZA1299_a_composition_s_row_sort_order_has_its_visible_label()
    {
        var composition = await CreateTypeAsync("Pairs sort label", "pairsSortLabel", t =>
        {
            t.IsComposition = true;
            AddProperty(t, "Meta", "pairsSortMeta", new TextProperty());
        });
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, composition.Id);
            var field = page.Locator($"{Shown} .zauber-type-prop-sort-field").First;
            var label = field.Locator(".zauber-type-prop-sort-label");
            await Assertions.Expect(label).ToHaveTextAsync("Sort order");
            await Assertions.Expect(label).ToBeVisibleAsync();
            var labelBox = (await label.BoundingBoxAsync())!;
            var stepper = (await field.Locator(".rz-numeric").BoundingBoxAsync())!;
            Assert.Equal(labelBox.X + labelBox.Width + 10, stepper.X, 1);
            Assert.Equal(labelBox.Y + labelBox.Height / 2, stepper.Y + stepper.Height / 2, 1);
        }
        finally
        {
            await DeleteTypeAsync(composition.Id);
        }
    }

    // t03-b, t03-c: the validation panel's "Required message" and "Pattern message"; Change alias's "Was {alias}." with the
    // alias in the code face
    [Fact]
    public async Task ZA1299_the_validation_labels_and_change_alias_s_old_alias_are_as_drawn()
    {
        var type = await CreateTypeAsync("Pairs validation", "pairsValidation", t => AddProperty(t, "Title", "title", new TextProperty()));
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);
            var panel = page.Locator(Panel);

            await page.GetByRole(AriaRole.Button, new() { Name = "Validation of Title", Exact = true }).ClickAsync();
            await Assertions.Expect(panel.Locator("label[for=propertyValidationRequiredMessage]")).ToHaveTextAsync("Required message");
            await Assertions.Expect(panel.Locator("label[for=propertyValidationPatternMessage]")).ToHaveTextAsync("Pattern message");
            await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();
            await Assertions.Expect(panel).ToHaveCountAsync(0);

            await PropertyRow(page, "title").Locator(".zauber-type-prop-alias").ClickAsync();
            var was = panel.Locator("#propertyChangeAliasHelp");
            await Assertions.Expect(was).ToHaveTextAsync("Was title.");
            var alias = was.Locator(".zauber-mono");
            await Assertions.Expect(alias).ToHaveTextAsync("title");
            Assert.Contains("monospace", await StyleAsync(alias, "font-family"));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
        }
    }

    // t07-b: an element type's "Preview image" row and its line, and the block label's help in the mock-up's shape
    [Fact]
    public async Task ZA1299_an_element_type_s_preview_image_and_block_label_rows_are_as_drawn()
    {
        var element = await CreateTypeAsync("Pairs element rows", "pairsElementRows", t => t.IsElementType = true);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, element.Id);
            await page.Locator($"{Head} .zauber-viewbar [role=radio]").Filter(new() { HasText = "Settings" }).ClickAsync();
            await Assertions.Expect(page.Locator("#contentTypePreviewImageLabel")).ToHaveTextAsync("Preview image");
            await Assertions.Expect(page.Locator("#contentTypePreviewImageDescription")).ToHaveTextAsync("Shown for this type in the block catalogue.");
            await Assertions.Expect(page.Locator("#contentTypeBlockLabelDescription")).ToHaveTextAsync(
                "How a block of this type is named in a list. Property aliases in double braces show their value: {{question}}. " +
                "{{$position}} is its place from 1, {{$index}} from 0. Empty: the block's name.");
        }
        finally
        {
            await DeleteTypeAsync(element.Id);
        }
    }

    private static Task<double> HeightAsync(ILocator locator) => locator.EvaluateAsync<double>("e => e.getBoundingClientRect().height");
}
