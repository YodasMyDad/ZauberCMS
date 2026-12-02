using System.Text.Json;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.RecycleBin;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// The after-P3 comparison with the approved mock-ups (UI programme P3x, `pairs-p3`): each defect it found (ZA-1005 to
/// ZA-1018) and each call on its notes (RV-280 to RV-286), checked by the computed style or the place the mock-up
/// draws. Every test failed before its fix. The tests that need editors make their own type and page under Legal and
/// remove them, so they run with the tests that add pages (TreeDataChangesCollection).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class MockupPairsTests(AdminSite site)
{
    private const string Footer = ".zauber-ws > .zauber-footer-actions";

    // ZA-1005: a destructive item's icon is in the danger colour as its text is, at rest and under the pointer, in both
    // themes (c06-a, p08-c, p08-d): Radzen's context menu rule drew it in text-secondary
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ZA1005_a_destructive_menu_item_s_icon_is_in_the_danger_colour(bool dark)
    {
        await using var context = await site.NewContextAsync(1440, 900, dark: dark);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await (await SidebarTree.ActionAsync(SidebarTree.Row(page, site.Data.HomeId), "more")).ClickAsync();
        var danger = SidebarTree.Menu(page).Locator(".zauber-menu-item--danger");
        await danger.WaitForAsync();
        var red = await TokenColourAsync(page, "--zauber-color-danger-text");

        Assert.Equal(red, await StyleAsync(danger.Locator(".rzi"), "color"));
        Assert.Equal(red, await StyleAsync(danger.Locator(".rz-navigation-item-text"), "color"));
        await danger.HoverAsync();
        await Assertions.Expect(danger.Locator(".rzi")).ToHaveCSSAsync("color", red);
        await Assertions.Expect(danger.Locator(".rz-navigation-item-text")).ToHaveCSSAsync("color", red);
    }

    // ZA-1006 at 390 (02d, c17-e, e01-b): a property's text box and drop-down are 44px targets and its text area 128px;
    // at 1440 they keep the desktop's 36px
    [Fact]
    public Task ZA1006_at_390_a_property_s_fields_are_44px_and_its_text_area_128px() =>
        WithEditorPageAsync("Fields at 390", 390, 844, async page =>
        {
            Assert.Equal(44, await HeightAsync(Group(page, "Title text").Locator("input.rz-textbox")), 1.0);
            var dropDown = Group(page, "Map key").Locator(".rz-dropdown");
            Assert.Equal(44, await HeightAsync(dropDown), 1.0);
            // Its text in the middle of the taller box, not at its top
            var box = await BoxAsync(dropDown);
            var label = await BoxAsync(dropDown.Locator(".rz-dropdown-label"));
            Assert.Equal(box.Y + box.Height / 2, label.Y + label.Height / 2, 1.0);
            Assert.Equal(128, await HeightAsync(Group(page, "Summary").Locator("textarea")), 1.0);

            await page.SetViewportSizeAsync(1440, 900);
            await Assertions.Expect(Group(page, "Title text").Locator("input.rz-textbox")).ToHaveCSSAsync("height", "36px");
        }, FieldsAt390());

    // ZA-1007 at 390 (02d, s09-d, p08-f): Back sits 4px down, under the row's 8px padding, so the first line is 48px
    [Fact]
    public Task ZA1007_at_390_Back_sits_4px_down() =>
        WithEditorPageAsync("Back at 390", 390, 844, async page =>
        {
            var row = page.Locator(".zauber-ws-head .zauber-ws-row").First;
            var back = row.Locator(":scope > .rz-button").First;
            Assert.Equal(12, (await BoxAsync(back)).Y - (await BoxAsync(row)).Y, 1.0);
        }, FieldsAt390());

    // ZA-1014 at 390 (e01-b, RV-285): the stepper's buttons are the decrease with "remove", then the increase with
    // "add", each a 44x44 target
    [Fact]
    public Task ZA1014_at_390_the_stepper_is_minus_then_plus_44px_each() =>
        WithEditorPageAsync("Stepper at 390", 390, 844, async page =>
        {
            var stepper = Group(page, "Quantity").Locator(".rz-numeric");
            var down = stepper.Locator(".rz-numeric-down");
            var up = stepper.Locator(".rz-numeric-up");
            var downBox = await BoxAsync(down);
            var upBox = await BoxAsync(up);
            Assert.True(downBox.X < upBox.X, $"Down at {downBox.X}, Up at {upBox.X}: the decrease comes first");
            Assert.Equal("\"remove\"", await GlyphAsync(down.Locator(".rzi")));
            Assert.Equal("\"add\"", await GlyphAsync(up.Locator(".rzi")));
            foreach (var box in new[] { downBox, upBox })
            {
                Assert.True(box.Width >= 44 && box.Height >= 44, $"a stepper button is {box.Width}x{box.Height}");
            }
        }, FieldsAt390());

    // ZA-1008: a closed drop-down's arrow is Material's expand_more chevron in text-secondary, its end 13px from the
    // box's edge, the plain one's (.zauber-dd, e10-a) and the chips one's (e02-a); Radzen drew a filled triangle in the
    // value's colour
    [Fact]
    public async Task ZA1008_a_closed_drop_down_s_arrow_is_the_grey_chevron_13px_from_its_end()
    {
        List<DataListItem> colours = [new() { Name = "Red", Value = "red" }, new() { Name = "Blue", Value = "blue" }];
        var made = await EditorTestPage.CreateAsync(site, "Drop-downs",
            new("Map key", "mapKey", new ApiKeysPickerProperty()),
            new("Colours", "colours", new DropdownListProperty(), J(new ListPropertySettingsModel { Items = colours })));
        IBrowserContext? context = null;
        try
        {
            context = await site.NewContextAsync(1440, 900);
            var page = await OpenAsync(context, made.PageId);
            var grey = await TokenColourAsync(page, "--zauber-color-text-secondary");

            foreach (var property in new[] { "Map key", "Colours" })
            {
                var dropDown = Group(page, property).Locator(".rz-dropdown");
                var arrow = dropDown.Locator(".rz-dropdown-trigger .rzi");
                Assert.Equal("\"expand_more\"", await GlyphAsync(arrow));
                Assert.Equal(grey, await StyleAsync(arrow, "color"));
                var gap = (await BoxAsync(dropDown)).X + (await BoxAsync(dropDown)).Width
                          - ((await BoxAsync(arrow)).X + (await BoxAsync(arrow)).Width);
                Assert.True(Math.Abs(gap - 13) <= 1, $"{property}: the arrow's end is {gap}px from the box's");
            }
        }
        finally
        {
            if (context != null)
            {
                await context.DisposeAsync();
            }

            await made.RemoveAsync();
        }
    }

    // ZA-1009: in the Save and publish ▾ menu the icon sits 16px before its text, the items are 240px and the menu
    // 248px with its padding (03, c02-a)
    [Fact]
    public async Task ZA1009_the_publish_menu_s_icons_sit_16px_before_their_text()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await OpenAsync(context, site.Data.AboutId);
        await page.Locator($"{Footer} .zauber-publish-toggle").ClickAsync();
        var menu = page.Locator($"{Footer} .zauber-publish-menu");
        await menu.WaitForAsync();

        Assert.Equal(248, (await BoxAsync(menu)).Width, 1.0);
        var items = menu.Locator(".zauber-publish-item");
        Assert.True(await items.CountAsync() > 0);
        for (var i = 0; i < await items.CountAsync(); i++)
        {
            var item = items.Nth(i);
            var icon = await BoxAsync(item.Locator(".rzi"));
            var text = await BoxAsync(item.Locator(".rzi + *"));
            Assert.Equal(240, (await BoxAsync(item)).Width, 1.0);
            Assert.Equal(16, text.X - (icon.X + icon.Width), 1.0);
        }
    }

    // ZA-1010: a notice is padded 14px above and below (the bin's, c11-b's, the validation summary's: .zauber-alert), a
    // small one under a control 10px (e11-a, e13-a: .zeb-alert-sm), and the bin notice's title has 2px under it
    [Fact]
    public async Task ZA1010_a_notice_is_padded_as_drawn()
    {
        var binned = await BinPage.BinnedPageAsync(site, $"Binned notice {Guid.NewGuid():N}"[..20], site.Data.LegalId);
        var made = await EditorTestPage.CreateAsync(site, "Small notice",
            new EditorTestProperty("Map key", "mapKey", new ApiKeysPickerProperty(), null, "an-old-rotated-key"));
        IBrowserContext? context = null;
        try
        {
            context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{binned.Id}");
            var notice = page.Locator(".zauber-recycled-notice");
            await notice.WaitForAsync();
            Assert.Equal("14px", await StyleAsync(notice, "paddingTop"));
            Assert.Equal("14px", await StyleAsync(notice, "paddingBottom"));
            Assert.Equal(2, (await BoxAsync(notice.Locator(".zauber-alert-text"))).Y
                            - ((await BoxAsync(notice.Locator(".zauber-alert-title"))).Y
                               + (await BoxAsync(notice.Locator(".zauber-alert-title"))).Height), 1.0);

            await AdminPage.GotoAsync(page, made.EditorUrl);
            var small = Group(page, "Map key").Locator(".zauber-alert-compact");
            await small.WaitForAsync();
            Assert.Equal("10px 12px", await StyleAsync(small, "padding"));
            await Assertions.Expect(small.Locator(".zauber-alert-icon")).ToHaveTextAsync("warning");
        }
        finally
        {
            if (context != null)
            {
                await context.DisposeAsync();
            }

            await made.RemoveAsync();
            await BinPage.DeleteAsync(site, binned.Id);
        }
    }

    // ZA-1011: Sort children's "Sort by" bar is a box head, 14px above and below its 32px buttons: 61px (c10-c)
    [Fact]
    public async Task ZA1011_the_sort_by_bar_is_61px()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await SidebarTree.ExpandAsync(page, SidebarTree.Row(page, site.Data.HomeId));
        await (await SidebarTree.ActionAsync(SidebarTree.Row(page, site.Data.ServicesId), "more")).ClickAsync();
        await SidebarTree.ChooseAsync(page, "Sort children…");
        var panel = await SidebarTree.PanelAsync(page);
        var bar = panel.Locator(".zauber-flow-head").First;
        await bar.WaitForAsync();

        Assert.Equal(61, (await BoxAsync(bar)).Height, 1.0);
    }

    // ZA-1012: Publish with descendants' title is 5px down, so its first line is centred on the 36px lead (c19-a; at 390
    // the two-line title pushes the body with it, c19-e), and the summary's banner has no top margin (c19-c)
    [Fact]
    public async Task ZA1012_the_publish_dialog_s_title_is_centred_on_its_lead_and_the_summary_sits_at_the_top()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var top = await site.Data.CreatePageAsync($"Pairs branch {suffix}", site.Data.LegalId);
        await site.Data.CreatePageAsync($"Pairs leaf {suffix}", top.Id);
        try
        {
            foreach (var (width, height) in new[] { (390, 844), (1440, 900) })
            {
                await using var context = await site.NewContextAsync(width, height);
                var page = await OpenAsync(context, top.Id);
                var dialog = await OpenPublishWithDescendantsAsync(page);
                var title = dialog.Locator(".zauber-dlg-head .zauber-page-title");
                var lead = await BoxAsync(dialog.Locator(".zauber-dlg-lead"));
                Assert.Equal("5px", await StyleAsync(title, "paddingTop"));
                Assert.Equal(lead.Y, (await BoxAsync(title)).Y, 1.0);
                // The body starts under the title's box (its first line 5px down): at 390 the title wraps
                Assert.True((await BoxAsync(dialog.Locator(".zauber-dlg-body"))).Y >= (await BoxAsync(title)).Y + (await BoxAsync(title)).Height - 1);

                if (width == 1440)
                {
                    await dialog.GetByRole(AriaRole.Button, new() { Name = "Publish with descendants" }).ClickAsync();
                    var done = dialog.Locator(".zauber-dlg-done");
                    await done.WaitForAsync();
                    Assert.Equal("0px", await StyleAsync(done, "marginTop"));
                    var body = dialog.Locator(".zauber-dlg-body");
                    Assert.Equal((await BoxAsync(body)).Y + Px(await StyleAsync(body, "paddingTop")), (await BoxAsync(done)).Y, 1.0);
                }
            }
        }
        finally
        {
            await site.Data.DeletePageAsync(top.Id);
        }
    }

    // ZA-1013: every token Monaco draws in the code editor is at least 4.5:1 on its background, in light (Monaco's vs
    // drew an HTML attribute's name #FF0000, 4.0:1) and in dark (vs-dark's HTML delimiters 4.22:1)
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ZA1013_the_code_editor_s_text_is_at_least_4_5_to_1(bool dark)
    {
        var made = await EditorTestPage.CreateAsync(site, "Code contrast",
            new EditorTestProperty("Embed code", "embedCode", new CodeEditorProperty(), """{"Language":"html","Height":200}""",
                "<div class=\"map\" data-zoom=\"4\"><!-- a map --></div>"));
        IBrowserContext? context = null;
        try
        {
            context = await site.NewContextAsync(1440, 900, dark: dark);
            var page = await OpenAsync(context, made.PageId);
            var lines = Group(page, "Embed code").Locator(".zauber-code-editor .view-lines");
            await Assertions.Expect(lines).ToContainTextAsync("class");
            // Once Monaco has coloured the HTML (its tokenizer comes a moment after the text): the attribute's name in a
            // span of its own
            await lines.Locator("span span", new() { HasTextRegex = new System.Text.RegularExpressions.Regex("^class$") })
                .First.WaitForAsync();

            var low = await lines.EvaluateAsync<string[]>(
                """
                l => {
                  const rgb = c => c.match(/\d+(\.\d+)?/g).slice(0, 3).map(Number);
                  const lum = c => { const [r, g, b] = rgb(c).map(v => { v /= 255; return v <= 0.04045 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4; }); return 0.2126 * r + 0.7152 * g + 0.0722 * b; };
                  const ratio = (a, b) => { const [x, y] = [lum(a), lum(b)].sort((p, q) => q - p); return (x + 0.05) / (y + 0.05); };
                  const back = getComputedStyle(l.closest('.monaco-editor').querySelector('.monaco-editor-background')).backgroundColor;
                  return [...l.querySelectorAll('span span')].filter(s => s.textContent.trim())
                    .map(s => [s.textContent, getComputedStyle(s).color, ratio(getComputedStyle(s).color, back)])
                    .filter(([, , r]) => r < 4.5).map(([t, c, r]) => `${t} ${c} ${r.toFixed(2)}:1 on ${back}`);
                }
                """);
            Assert.True(low.Length == 0, "under 4.5:1: " + string.Join("; ", low));
        }
        finally
        {
            if (context != null)
            {
                await context.DisposeAsync();
            }

            await made.RemoveAsync();
        }
    }

    // ZA-1015: the navigation item panel's Sort order is the stepper, 120px as e09-b draws it, its buttons 44×44 at 390
    // (e09-d, guide §6.2)
    [Fact]
    public async Task ZA1015_the_navigation_item_s_sort_order_is_the_stepper()
    {
        var made = await EditorTestPage.CreateAsync(site, "Sort order", new EditorTestProperty("Main navigation",
            "mainNavigation", new NavigationProperty(), null, J(new List<NavigationItem> { new() { Name = "Projects", Url = "/projects" } })));
        IBrowserContext? context = null;
        try
        {
            context = await site.NewContextAsync(1440, 900);
            var page = await OpenAsync(context, made.PageId);
            await Group(page, "Main navigation").GetByRole(AriaRole.Button, new() { Name = "Add item" }).ClickAsync();
            var panel = await SidebarTree.PanelAsync(page);
            var sortOrder = panel.Locator(".rz-numeric").Filter(new() { Has = page.GetByRole(AriaRole.Spinbutton, new() { Name = "Sort order" }) });
            await Assertions.Expect(sortOrder).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("\\bzauber-num\\b"));
            Assert.Equal(120, (await BoxAsync(sortOrder)).Width, 1.0);

            await page.SetViewportSizeAsync(390, 844);
            await Assertions.Expect(sortOrder).ToHaveCSSAsync("min-width", "200px");
            foreach (var button in new[] { sortOrder.Locator(".rz-numeric-down"), sortOrder.Locator(".rz-numeric-up") })
            {
                var box = await BoxAsync(button);
                Assert.True(box.Width >= 44 && box.Height >= 44, $"a stepper button is {box.Width}×{box.Height}");
            }
        }
        finally
        {
            if (context != null)
            {
                await context.DisposeAsync();
            }

            await made.RemoveAsync();
        }
    }

    // ZA-1016: the picker panels' boxes have their 1px divider edge (e04-b, e05-i)
    [Fact]
    public Task ZA1016_the_picker_panels_boxes_have_their_edge() =>
        WithEditorPageAsync("Picker edges", 1440, 900, async page =>
        {
            var divider = await TokenColourAsync(page, "--zauber-color-divider");
            await Group(page, "Related pages").GetByRole(AriaRole.Button, new() { Name = "Add content" }).ClickAsync();
            var panel = await SidebarTree.PanelAsync(page);
            var box = panel.Locator(".zauber-picker-box").First;
            await box.WaitForAsync();
            Assert.Equal("1px solid " + divider, await BorderAsync(box));
            await panel.GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();
            await page.Locator("[data-zauber-panel]").WaitForAsync(new() { State = WaitForSelectorState.Detached });

            await Group(page, "Gallery").GetByRole(AriaRole.Button, new() { Name = "Add media" }).ClickAsync();
            panel = await SidebarTree.PanelAsync(page);
            box = panel.Locator(".zauber-picker-box").First;
            await box.WaitForAsync();
            Assert.Equal("1px solid " + divider, await BorderAsync(box));
        }, Pickers());

    // ZA-1017: the content picker's search box draws no clear button of the browser's own while it has text and the
    // pointer (e04-b draws none; Chromium's is #3D68AE, no token)
    [Fact]
    public Task ZA1017_the_search_box_draws_no_clear_button_of_the_browser_s() =>
        WithEditorPageAsync("Picker search", 1440, 900, async page =>
        {
            await Group(page, "Related pages").GetByRole(AriaRole.Button, new() { Name = "Add content" }).ClickAsync();
            var panel = await SidebarTree.PanelAsync(page);
            var search = panel.GetByRole(AriaRole.Searchbox, new() { Name = "Search content" });
            await search.FillAsync("About");
            await search.HoverAsync();
            Assert.Equal(0, await SearchClearPixelsAsync(page, search));
        }, Pickers());

    // ZA-1018: the media picker draws one 1px line under its tabs, the band's, as e05-i (the tab strip drew its own too)
    [Fact]
    public Task ZA1018_the_media_picker_has_one_line_under_its_tabs() =>
        WithEditorPageAsync("Media picker tabs", 1440, 900, async page =>
        {
            await Group(page, "Gallery").GetByRole(AriaRole.Button, new() { Name = "Add media" }).ClickAsync();
            var panel = await SidebarTree.PanelAsync(page);
            var tabs = panel.Locator(".zauber-media-picker-tabs");
            await tabs.WaitForAsync();
            Assert.Equal("0px", await StyleAsync(tabs.Locator(".rz-tabview-nav"), "borderBottomWidth"));
            Assert.Equal("1px", await StyleAsync(tabs, "borderBottomWidth"));
        }, Pickers());

    // RV-281: the media picker's tree shows an image by its type's icon, not a thumbnail, as e05-i draws it and as
    // Umbraco's media tree items do; the Media section's tree keeps its thumbnails (b05-a)
    [Fact]
    public Task RV281_the_media_picker_s_tree_shows_icons_not_thumbnails() =>
        WithEditorPageAsync("Media picker tree", 1440, 900, async page =>
        {
            await Group(page, "Gallery").GetByRole(AriaRole.Button, new() { Name = "Add media" }).ClickAsync();
            var panel = await SidebarTree.PanelAsync(page);
            var images = panel.Locator(".rz-treenode-content")
                .Filter(new() { Has = page.Locator($"[data-zauber-tree-item=\"{site.Data.ImagesFolderId:D}\"]") });
            await SidebarTree.ExpandAsync(page, images);
            var hero = panel.Locator(".rz-treenode-content")
                .Filter(new() { Has = page.Locator($"[data-zauber-tree-item=\"{site.Data.HeroImageId:D}\"]") });
            await Assertions.Expect(hero.Locator(".rz-treenode-label .rzi")).ToHaveTextAsync("image");
            await Assertions.Expect(panel.Locator(".zauber-tree-thumb")).ToHaveCountAsync(0);
        }, Pickers());

    // RV-283: a pressed tool of the ZauberCMS editor (the paragraph's alignment, Bold in bold text) is Umbraco's
    // outline look: no fill, the control's edge, the title colour; the package filled it with the accent
    [Fact]
    public async Task RV283_a_pressed_tool_of_the_ZauberCMS_editor_is_outlined_not_filled()
    {
        var made = await EditorTestPage.CreateAsync(site, "Pressed tools",
            new EditorTestProperty("Introduction", "introduction", new ZauberCMSEditorProperty(), null, "<p>Fenwick Hale.</p>"));
        IBrowserContext? context = null;
        try
        {
            context = await site.NewContextAsync(1440, 900);
            var page = await OpenAsync(context, made.PageId);
            var pressed = Group(page, "Introduction").Locator(".rte-toolbar-btn[aria-pressed=true]").First;
            await pressed.WaitForAsync();

            Assert.Equal("rgba(0, 0, 0, 0)", await StyleAsync(pressed, "backgroundColor"));
            Assert.Equal(await TokenColourAsync(page, "--zauber-color-text-title"), await StyleAsync(pressed, "color"));
            Assert.Equal(await TokenColourAsync(page, "--zauber-color-border-control") + " 0px 0px 0px 1px inset",
                await StyleAsync(pressed, "boxShadow"));
        }
        finally
        {
            if (context != null)
            {
                await context.DisposeAsync();
            }

            await made.RemoveAsync();
        }
    }

    // RV-284: TinyMCE's script never loads here (the harness answers other hosts with an image), so TinyMCE.Blazor's own
    // text area is what shows: it is named by the property (axe label), as Umbraco names its editor
    [Fact]
    public async Task RV284_the_TinyMCE_fallback_text_area_is_named_by_its_property()
    {
        var made = await EditorTestPage.CreateAsync(site, "TinyMCE fallback",
            new EditorTestProperty("Body", "body", new TinyMceProperty(), null, "<p>Text in TinyMCE.</p>"));
        IBrowserContext? context = null;
        try
        {
            context = await site.NewContextAsync(1440, 900);
            var page = await OpenAsync(context, made.PageId);
            var area = Group(page, "Body").Locator(".zauber-tinymce textarea");
            await area.WaitForAsync();

            await Assertions.Expect(area).ToHaveAccessibleNameAsync("Body");
            Assert.Equal(await TokenColourAsync(page, "--zauber-color-border-control"), await StyleAsync(area, "borderTopColor"));
        }
        finally
        {
            if (context != null)
            {
                await context.DisposeAsync();
            }

            await made.RemoveAsync();
        }
    }

    // ---- Steps ----

    // Makes an editor page of these properties, opens it at this size and runs the check; removes the page after
    private async Task WithEditorPageAsync(string name, int width, int height, Func<IPage, Task> check,
        EditorTestProperty[] properties, bool dark = false)
    {
        var made = await EditorTestPage.CreateAsync(site, name, properties);
        IBrowserContext? context = null;
        try
        {
            context = await site.NewContextAsync(width, height, dark: dark);
            await check(await OpenAsync(context, made.PageId));
        }
        finally
        {
            if (context != null)
            {
                await context.DisposeAsync();
            }

            await made.RemoveAsync();
        }
    }

    private static EditorTestProperty[] FieldsAt390() =>
    [
        new("Title text", "titleText", new TextProperty(), null, "Spring opening"),
        new("Summary", "summary", new TextAreaProperty(), null, "Doors open at nine."),
        new("Quantity", "quantity", new NumericProperty(), J(new NumericPropertySettingsModel()), "42"),
        new("Map key", "mapKey", new ApiKeysPickerProperty())
    ];

    private static EditorTestProperty[] Pickers() =>
    [
        new("Related pages", "relatedPages", new ContentPickerProperty(), J(new ContentPickerSettings { MaxAllowed = 5 })),
        new("Gallery", "gallery", new MediaPickerProperty(), J(new MediaPickerSettings { MaxAllowed = 5 }))
    ];

    private static async Task<string> BorderAsync(ILocator box) =>
        await StyleAsync(box, "borderTopWidth") + " " + await StyleAsync(box, "borderTopStyle") + " " +
        await StyleAsync(box, "borderTopColor");

    private static async Task<IPage> OpenAsync(IBrowserContext context, Guid id)
    {
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{id}");
        await page.Locator(".zauber-ws-head input.zauber-name-input").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
        return page;
    }

    private static async Task<ILocator> OpenPublishWithDescendantsAsync(IPage page)
    {
        await page.Locator($"{Footer} .zauber-publish-toggle").ClickAsync();
        await page.Locator($"{Footer} .zauber-publish-menu").GetByRole(AriaRole.Menuitem).First.ClickAsync();
        var dialog = page.Locator(".rz-dialog.zauber-dlg-run");
        await Assertions.Expect(dialog).ToBeVisibleAsync();
        // Once Radzen's opening (a scale from the centre) has ended: its box no longer changes
        var box = await BoxAsync(dialog);
        for (var tries = 0; tries < 30; tries++)
        {
            await Task.Delay(100);
            var next = await BoxAsync(dialog);
            if (Math.Abs(next.Width - box.Width) < 0.5 && Math.Abs(next.Y - box.Y) < 0.5)
            {
                break;
            }

            box = next;
        }

        return dialog;
    }

    // How many pixels at the search box's end differ from its background: Chromium's clear "×" draws there while the box
    // has text and the pointer
    private static async Task<int> SearchClearPixelsAsync(IPage page, ILocator search)
    {
        var box = await BoxAsync(search);
        var shot = await page.ScreenshotAsync(new PageScreenshotOptions
        {
            Clip = new Clip { X = box.X + box.Width - 32, Y = box.Y + 6, Width = 26, Height = box.Height - 12 },
            Animations = ScreenshotAnimations.Disabled
        });
        var background = await StyleAsync(search, "backgroundColor");
        return await page.EvaluateAsync<int>(
            """
            async ([data, back]) => {
              const img = await createImageBitmap(await (await fetch('data:image/png;base64,' + data)).blob());
              const canvas = document.createElement('canvas');
              canvas.width = img.width; canvas.height = img.height;
              const ctx = canvas.getContext('2d');
              ctx.drawImage(img, 0, 0);
              const px = ctx.getImageData(0, 0, img.width, img.height).data;
              const [r, g, b] = back.match(/\d+/g).map(Number);
              let off = 0;
              for (let i = 0; i < px.length; i += 4) {
                if (Math.abs(px[i] - r) + Math.abs(px[i + 1] - g) + Math.abs(px[i + 2] - b) > 24) off++;
              }
              return off;
            }
            """, new object[] { Convert.ToBase64String(shot), background });
    }

    private static ILocator Group(IPage page, string property) =>
        page.Locator($"[role=group][aria-label=\"{property}\"]").First;

    private static async Task<LocatorBoundingBoxResult> BoxAsync(ILocator locator) =>
        await locator.BoundingBoxAsync() ?? throw new InvalidOperationException("Not shown: " + locator);

    private static async Task<float> HeightAsync(ILocator locator) => (await BoxAsync(locator)).Height;

    private static Task<string> StyleAsync(ILocator locator, string property) =>
        locator.EvaluateAsync<string>("(e, p) => getComputedStyle(e)[p]", property);

    // The glyph a Radzen icon draws: its ::before content (Radzen's .rzi-* classes)
    private static Task<string> GlyphAsync(ILocator icon) =>
        icon.EvaluateAsync<string>("e => getComputedStyle(e, '::before').content");

    // A token's colour as the browser computes it (rgb(…))
    private static Task<string> TokenColourAsync(IPage page, string token) => page.EvaluateAsync<string>(
        "t => { const e = document.createElement('i'); e.style.color = `var(${t})`; document.body.append(e); " +
        "const c = getComputedStyle(e).color; e.remove(); return c; }", token);

    private static float Px(string value) => float.Parse(value.Replace("px", ""), System.Globalization.CultureInfo.InvariantCulture);

    private static string J<T>(T value) => JsonSerializer.Serialize(value);
}
