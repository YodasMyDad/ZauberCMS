using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.PropertySettings;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Models;

namespace ZauberCMS.Admin.E2E.Accessibility;

/// <summary>
/// ZA-1340: a focused text-type input draws the one focus ring, 2px at a 2px offset in <c>color-focus</c> (guide §4.8,
/// §6.2), in every section: Radzen's text box, text area, number box, password box, date picker's box and a list box's
/// filter. Radzen's own focus rule draws <c>--rz-input-focus-outline</c>, none in the Standard theme, so a focused box
/// had only its accent edge and a 1px shadow (the P5 pairs, lane p6f's pairs).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class TextInputFocusRingTests(AdminSite site)
{
    [Fact]
    public async Task ZA1340_every_text_type_input_draws_the_2px_ring_at_a_2px_offset()
    {
        var type = await SettingsTypes.MakeAsync(site, "Focus ring type",
            ("Event date", new DatePickerProperty(), new DatePickerPropertySettingsModel()));
        var missing = new List<string>();
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();

            // Structure: the name, the description, a property's description, Add tab's sort order, the list box's filter
            await AdminPage.GotoAsync(page, $"/admin/structure/updatecontentype/{type.Id}");
            await AdminPage.WaitForLoadedAsync(page);
            await CheckAsync(page, page.Locator(".zauber-ws-head input.zauber-name-input"), null, "type name", missing);
            await CheckAsync(page, page.Locator(".zauber-ws-head input.zauber-ws-description"), null, "type description", missing);
            await CheckAsync(page, page.Locator("textarea.zauber-type-prop-description").First, null, "property description", missing);
            await page.Locator(".zauber-ws-tools").GetByRole(AriaRole.Button, new() { Name = "Add tab", Exact = true }).ClickAsync();
            var panel = page.Locator("[data-zauber-panel]");
            var numeric = panel.Locator(".rz-numeric").First;
            await CheckAsync(page, numeric.Locator("input"), numeric, "number box", missing);
            await panel.GetByRole(AriaRole.Button, new() { Name = "Cancel", Exact = true }).ClickAsync();
            await Assertions.Expect(panel).ToHaveCountAsync(0);

            // The date picker's box, in its settings panel
            await page.GetByRole(AriaRole.Button, new() { Name = "Edit the settings of Event date", Exact = true }).ClickAsync();
            await CheckAsync(page, panel.Locator(".rz-datepicker > input.rz-inputtext").First, null, "date picker", missing);
            await panel.GetByRole(AriaRole.Button, new() { Name = "Cancel", Exact = true }).ClickAsync();
            await Assertions.Expect(panel).ToHaveCountAsync(0);

            await page.Locator(".zauber-ws-head .zauber-viewbar [role=radio]").Filter(new() { HasText = "Templates" }).ClickAsync();
            await CheckAsync(page, page.Locator(".zauber-ws-scroll .zauber-listbox .rz-listbox-filter-container input").First, null,
                "list box filter", missing);

            // Content: the page's name
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{site.Data.AboutId}");
            await AdminPage.WaitForLoadedAsync(page);
            await CheckAsync(page, page.Locator(".zauber-ws-head input.zauber-name-input"), null, "page name", missing);

            // Media: the item's name
            await AdminPage.GotoAsync(page, $"/admin/media/updatemedia/{site.Data.HeroImageId}");
            await AdminPage.WaitForLoadedAsync(page);
            await CheckAsync(page, page.Locator(".zauber-ws-head input.zauber-name-input"), null, "media name", missing);

            // Settings: a text box of Global settings
            await AdminPage.GotoAsync(page, "/admin/settings/globalsettings");
            await AdminPage.WaitForLoadedAsync(page);
            await CheckAsync(page, page.Locator(".zauber-ws-scroll input.rz-textbox:visible").First, null, "global settings text box", missing);

            // Users: a user's text box, and the password box of Your account
            await AdminPage.GotoAsync(page, $"/admin/users/edit/{site.Data.EditorUserId}");
            await AdminPage.WaitForLoadedAsync(page);
            await CheckAsync(page, page.Locator(".zauber-ws-scroll input.rz-textbox:visible").First, null, "user text box", missing);
            await page.Locator(".rz-header [data-zauber-profile]").ClickAsync();
            await page.Locator(".rz-context-menu .zauber-account-menu .rz-navigation-item-text").Filter(new() { HasText = "Your account" }).ClickAsync();
            await CheckAsync(page, panel.Locator("input[type=password]").First, null, "password box", missing);
        }
        finally
        {
            await SettingsTypes.DeleteAsync(site, type.Id);
        }

        Assert.True(missing.Count == 0, "No 2px focus ring at a 2px offset:\n" + string.Join("\n", missing));
    }

    // ZA-1342: a drop-down and a colour box reached by Tab draw the ring too (the keyboard pass of lane p5g's panels)
    [Fact]
    public async Task ZA1342_a_drop_down_and_a_colour_box_draw_the_ring_on_keyboard_focus()
    {
        var type = await SettingsTypes.MakeAsync(site, "Focus ring choices",
            ("Sidebar", new TinyMceProperty(), new TinyMcePropertySettingsModel()),
            ("Accent", new ColourThemePickerProperty(), new ColourThemePickerSettings()));
        var missing = new List<string>();
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/structure/updatecontentype/{type.Id}");
            await AdminPage.WaitForLoadedAsync(page);
            var panel = page.Locator("[data-zauber-panel]");
            foreach (var (property, control, what) in new[] { ("Sidebar", ".rz-dropdown", "drop-down"), ("Accent", ".rz-colorpicker", "colour box") })
            {
                await page.GetByRole(AriaRole.Button, new() { Name = $"Edit the settings of {property}", Exact = true }).ClickAsync();
                await AdminPage.WaitForLoadedAsync(page);
                var target = panel.Locator(control).First;
                for (var tries = 0; tries < 8 && !await target.EvaluateAsync<bool>("e => e === document.activeElement"); tries++)
                {
                    await page.Keyboard.PressAsync("Tab");
                }

                await CheckAsync(page, target, null, what, missing);
                await panel.GetByRole(AriaRole.Button, new() { Name = "Cancel", Exact = true }).ClickAsync();
                await Assertions.Expect(panel).ToHaveCountAsync(0);
            }
        }
        finally
        {
            await SettingsTypes.DeleteAsync(site, type.Id);
        }

        Assert.True(missing.Count == 0, "No 2px focus ring at a 2px offset:" + Environment.NewLine + string.Join(Environment.NewLine, missing));
    }

    // Focus the input; the ring is on it, or on its box (the number box rings its whole box while its input has the focus)
    private static async Task CheckAsync(IPage page, ILocator input, ILocator? ringed, string what, List<string> missing)
    {
        if (!await input.EvaluateAsync<bool>("e => e === document.activeElement"))
        {
            await input.FocusAsync();
        }

        await Assertions.Expect(input).ToBeFocusedAsync();
        var ring = await (ringed ?? input).EvaluateAsync<string[]>(
            "e => { const s = getComputedStyle(e); return [s.outlineStyle, s.outlineWidth, s.outlineOffset, s.outlineColor]; }");
        var focus = await page.EvaluateAsync<string>(
            "() => { const p = document.createElement('i'); p.style.color = 'var(--zauber-color-focus)'; document.body.append(p); " +
            "const c = getComputedStyle(p).color; p.remove(); return c; }");
        if (ring[0] != "solid" || ring[1] != "2px" || ring[2] != "2px" || ring[3] != focus)
        {
            missing.Add($"{what}: {string.Join(" ", ring)} (the ring: solid 2px 2px {focus})");
        }

        // The accent border and the ring with the 2px gap between them: no 1px shadow in the gap (the mock-ups'
        // .is-focus), except on the band's name and description, which draw theirs
        var shadow = await (ringed ?? input).EvaluateAsync<string>(
            "e => e.matches('.zauber-name-input, .zauber-ws-description') ? 'none' : getComputedStyle(e).boxShadow");
        if (shadow != "none")
        {
            missing.Add($"{what}: a shadow in the ring's gap ({shadow})");
        }
    }
}
