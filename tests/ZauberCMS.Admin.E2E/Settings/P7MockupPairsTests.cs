using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Admin.E2E.Users;
using ZauberCMS.Admin.E2E.Workspace;
using ZauberCMS.Components.Editors;
using ZauberCMS.Core;
using ZauberCMS.Core.Seo.Interfaces;
using ZauberCMS.Core.Seo.Models;
using ZauberCMS.Core.Seo.Parameters;

namespace ZauberCMS.Admin.E2E.Settings;

/// <summary>
/// The after-P7 comparison with the approved mock-ups (UI programme P7x, `pairs-p7`): each defect it found (ZA-1243 to
/// ZA-1257), checked by the computed style or the place the mock-up draws. Every test failed before its fix. The tests
/// that need a role, a user, a redirect or a page of their own make them and remove them; the page goes under Legal,
/// so they run with the tests that add pages (TreeDataChangesCollection).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class P7MockupPairsTests(AdminSite site)
{
    // ZA-1243: Global settings' two numbers are the one stepper (zauber-num, guide §6.2; p06-a): its arrows behind a
    // hairline at 1440, "−" and "+" 44px each in a 46px box at 390
    [Theory]
    [InlineData(1440, 36)]
    [InlineData(390, 46)]
    public async Task ZA1243_the_settings_numbers_are_the_one_stepper(int width, int height)
    {
        await using var context = await site.NewContextAsync(width, width == 390 ? 844 : 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/settings/globalsettings");
        await page.Locator(".zauber-ws-tabs [role=tab]").Nth(1).ClickAsync();
        var numbers = page.Locator("[role=tabpanel]:not([hidden]) .rz-numeric");
        await Assertions.Expect(numbers).ToHaveCountAsync(2);
        for (var i = 0; i < 2; i++)
        {
            await Assertions.Expect(numbers.Nth(i)).ToHaveClassAsync(new System.Text.RegularExpressions.Regex(@"\bzauber-num\b"));
            Assert.Equal(height, await HeightAsync(numbers.Nth(i)), 1.0);
        }
    }

    // ZA-1244: the dictionary's key is the system monospace at the small size, 13px (p03-d, p03-e, p03-f, p20-e), in the
    // list and in the item's panel
    [Fact]
    public async Task ZA1244_the_dictionary_key_is_13px()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/settings/languagedictionaries");
        var key = page.GetByRole(AriaRole.Button, new() { Name = "Navigation.Home", Exact = true }).First;
        Assert.Equal("13px", await StyleAsync(key, "font-size"));
        await key.ClickAsync();
        var panel = await SidebarTree.PanelAsync(page);
        Assert.Equal("13px", await StyleAsync(panel.Locator("input[name=languageDictionaryKey]"), "font-size"));
    }

    // ZA-1245: at 768px and below a card's first row keeps its space-5 top (p06-c, p20-e: it was 16px, every row under it
    // 4px high); a two-line text area in a row is 58px, its line 20px and space-2 over and under (p03-e: 56px)
    [Fact]
    public async Task ZA1245_a_card_s_first_row_keeps_its_20px_and_a_text_area_its_lines()
    {
        await using var context = await site.NewContextAsync(390, 844);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/settings/globalsettings");
        await page.Locator(".zauber-ws-tabs [role=tab]").Nth(2).ClickAsync();
        var first = page.Locator("[role=tabpanel]:not([hidden]) .zauber-box-body > .zauber-prop-row:first-child > .zauber-prop").First;
        Assert.Equal("20px", await StyleAsync(first, "padding-top"));

        await page.SetViewportSizeAsync(1440, 900);
        await AdminPage.GotoAsync(page, "/admin/settings/languagedictionaries");
        await page.GetByRole(AriaRole.Button, new() { Name = "Navigation.Home", Exact = true }).First.ClickAsync();
        var panel = await SidebarTree.PanelAsync(page);
        var text = panel.Locator("textarea").First;
        await text.WaitForAsync();
        Assert.Equal("20px", await StyleAsync(text, "line-height"));
        Assert.Equal("8px", await StyleAsync(text, "padding-top"));
        Assert.Equal("8px", await StyleAsync(text, "padding-bottom"));
    }

    // ZA-1246: at 390 the selected tab's 2px underline is all inside the tab strip, which clips what is under it (p06-c:
    // one pixel showed)
    [Fact]
    public async Task ZA1246_at_390_the_selected_tab_s_underline_shows_both_its_pixels()
    {
        await using var context = await site.NewContextAsync(390, 844);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/settings/globalsettings");
        var inside = await page.Locator(".zauber-ws-tabs .rz-tabview-selected").EvaluateAsync<bool>(
            """
            li => {
              const nav = li.closest('.rz-tabview-nav').getBoundingClientRect();
              const after = getComputedStyle(li, '::after');
              const end = li.getBoundingClientRect().bottom - parseFloat(after.bottom);
              return parseFloat(after.height) === 2 && end <= nav.bottom + 0.5 && end - 2 >= nav.top;
            }
            """);
        Assert.True(inside, "The underline runs under the tab strip's clipped edge");
    }

    // ZA-1247: the list's pager pads 10px and puts its pages 2px apart (p21-a: 8px and 4px); at 390 a stacked row's
    // "…" is space-4 from the card's edge (p20-d: space-2) and an audit row is the shared 64px row with 8px (p07-b)
    [Fact]
    public async Task ZA1247_the_list_s_pager_and_stacked_rows_measure_as_drawn()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/settings/auditlog");
        var pager = page.Locator(".zauber-list-pager").First;
        await pager.WaitForAsync();
        Assert.Equal("10px", await StyleAsync(pager, "padding-top"));
        Assert.Equal("10px", await StyleAsync(pager, "padding-bottom"));
        Assert.Equal("2px", await StyleAsync(page.Locator(".zauber-list-pages").First, "column-gap"));

        await page.SetViewportSizeAsync(390, 844);
        await AdminPage.GotoAsync(page, "/admin/settings/auditlog");
        var row = page.Locator(".zauber-list-stack li:visible").First;
        await row.WaitForAsync();
        Assert.Equal("8px", await StyleAsync(row, "padding-top"));
        Assert.True(await HeightAsync(row) >= 64 - 0.5, "An audit row is at least the stacked list's 64px");
        await AdminPage.GotoAsync(page, "/admin/settings/languages");
        Assert.Equal("16px", await StyleAsync(page.Locator(".zauber-list-stack li:visible").Last, "padding-right"));
    }

    // ZA-1248: a settings list's row "…" opens its menu a step (4px) under the button, its end on the button's end
    // (p20-c), whether clicked or pressed: it opened 9px over the button's foot and past the card. At 390 the stacked
    // list's button is the one (the table's is hidden)
    [Theory]
    [InlineData(1440, 900)]
    [InlineData(390, 844)]
    public async Task ZA1248_a_row_menu_opens_under_its_button_end_aligned(int width, int height)
    {
        await using var context = await site.NewContextAsync(width, height);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/settings/languages");
        var more = page.Locator(".zauber-list-row-actions button:visible").Last;
        var button = await BoxAsync(more);
        await more.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        var menu = page.Locator(".rz-context-menu").Last;
        await page.Locator(".rz-context-menu .zauber-action-menu").WaitForAsync();
        await page.WaitForTimeoutAsync(300);
        var at = await BoxAsync(menu);
        Assert.Equal(button.Y + button.Height + 4, at.Y, 1.0);
        Assert.Equal(button.X + button.Width, at.X + at.Width, 1.0);
    }

    // ZA-1249: the sidebar's group captions sit a space-3 step under what is above them (b07-a, p03-a): the first under
    // the section's head too (it had none), and between groups 12px (it was 20px)
    [Fact]
    public async Task ZA1249_the_sidebar_s_group_captions_are_a_step_under_what_is_above()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/settings/globalsettings");
        var steps = await page.EvaluateAsync<double[]>(
            """
            () => {
              const groups = [...document.querySelectorAll('.rz-sidebar .zauber-nav-group')];
              const out = [parseFloat(getComputedStyle(groups[0].querySelector('.zauber-group-head')).marginTop)];
              for (let i = 1; i < groups.length; i++) {
                const head = groups[i].querySelector('.zauber-group-head');
                const rows = groups[i - 1].querySelectorAll('.rz-treenode-content, .zauber-group-head');
                if (head && rows.length) out.push(head.getBoundingClientRect().top - rows[rows.length - 1].getBoundingClientRect().bottom);
              }
              return out;
            }
            """);
        Assert.True(steps.Length >= 3, "Settings has several groups");
        Assert.All(steps, s => Assert.Equal(12, s, 1.0));
    }

    // ZA-1250: a side panel's summary is a step (space-5) above its first card (guide §6.6; p24-d: 16px) and its
    // footer's buttons are space-3 apart (the panel shell's .zp-foot; p24-b: 8px)
    [Fact]
    public async Task ZA1250_a_panel_s_summary_and_footer_are_spaced_as_drawn()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/seo/redirects");
        await page.Locator(".zauber-ws-actions").GetByRole(AriaRole.Button, new() { Name = "Create redirect" }).ClickAsync();
        var panel = await SidebarTree.PanelAsync(page);
        var cancel = await BoxAsync(panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Cancel" }));
        var save = await BoxAsync(panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save" }));
        Assert.Equal(12, save.X - (cancel.X + cancel.Width), 1.0);

        // A loop, refused: the summary over the card
        await panel.GetByLabel("From URL").FillAsync("/about-us");
        await panel.GetByLabel("To URL").FillAsync("/old-about");
        await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();
        var summary = await BoxAsync(panel.Locator(".zauber-form-errors"));
        var card = await BoxAsync(panel.Locator(".zauber-tabcard").First);
        Assert.Equal(20, card.Y - (summary.Y + summary.Height), 1.0);
    }

    // ZA-1251: the regex note is a step (space-3) under its switch (p24-c: 8px), and in the list the To URL is space-1
    // further from its arrow (p24-a: 9px from the arrow against 12)
    [Fact]
    public async Task ZA1251_the_redirect_s_regex_note_and_arrow_are_spaced_as_drawn()
    {
        const string from = "^/e2e-p7x-regex/.*";
        var saved = await site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<ISeoService>().SaveRedirectAsync(
            new SaveRedirectParameters { Redirect = new SeoRedirect { Name = "E2E regex", FromUrl = from, ToUrl = "/journal", IsRegex = true } })).Entity!);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/seo/redirects");
            var row = page.Locator(".zauber-list-wide tbody tr").Filter(new() { Has = page.Locator($"button[title=\"{from}\"]") });
            Assert.Equal("4px", await StyleAsync(row.Locator(".zauber-seo-to-arrow"), "margin-right"));

            await row.Locator($"button[title=\"{from}\"]").ClickAsync();
            var panel = await SidebarTree.PanelAsync(page);
            var note = panel.Locator(".zauber-redirect-regex-help");
            await note.WaitForAsync();
            Assert.Equal("12px", await StyleAsync(note, "margin-top"));
        }
        finally
        {
            await site.Data.AsAdministratorAsync(async sp =>
                (await sp.GetRequiredService<ISeoService>().DeleteRedirectAsync(new DeleteRedirectParameters { Id = saved.Id })).Success);
        }
    }

    // ZA-1252: the sitemap's content types are the checkbox list (its header on surface-alt, a bordered filter: p25-b),
    // and the filter shows its keyboard focus with the text box's ring, not its border's colour alone (keyboard pass)
    [Fact]
    public async Task ZA1252_the_sitemap_s_content_types_are_the_checkbox_list_with_a_focus_ring()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/seo/sitemaps");
        await page.Locator(".zauber-list-wide tbody tr button").First.ClickAsync();
        var panel = await SidebarTree.PanelAsync(page);
        var list = panel.Locator(".rz-listbox");
        await Assertions.Expect(list).ToHaveClassAsync(new System.Text.RegularExpressions.Regex(@"\bzauber-checklist\b"));
        var filter = list.Locator(".rz-listbox-filter-container input");
        await filter.FocusAsync();
        await page.Keyboard.PressAsync("Shift+Tab");
        await page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(filter).ToBeFocusedAsync();
        Assert.NotEqual("none", await StyleAsync(filter, "box-shadow"));
    }

    // ZA-1253: in the SEO property's checker tab the address row starts a row's space-5 under the tab strip (p26-b: it
    // was 36px, the strip's step on top of the row's) and its label sits level with its box (it had lost its space-2)
    [Fact]
    public async Task ZA1253_the_seo_property_s_checker_row_sits_as_a_card_s_row()
    {
        var made = await EditorTestPage.CreateAsync(site, "P7x SEO tab", new EditorTestProperty("SEO", "seo", new SeoProperty()));
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, made.EditorUrl);
            var seo = page.Locator("[role=group][aria-label='SEO']");
            await seo.GetByRole(AriaRole.Tab, new() { Name = "SEO checker" }).ClickAsync();
            var strip = await BoxAsync(seo.Locator(".rz-tabview-nav"));
            var address = seo.GetByRole(AriaRole.Textbox, new() { Name = "Page address" });
            await address.WaitForAsync();
            Assert.Equal(20, (await BoxAsync(address)).Y - (strip.Y + strip.Height), 1.0);
            var label = seo.Locator("[role=tabpanel]:not([hidden]) .zauber-prop-label").First;
            Assert.Equal("8px", await StyleAsync(label, "padding-top"));
        }
        finally
        {
            await made.RemoveAsync();
        }
    }

    // ZA-1254: the user page's "Last updated" icon is the small icon (18px), so the band is the mock-ups' (p04-b: 20px)
    [Fact]
    public async Task ZA1254_the_user_page_s_meta_icon_is_18px()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, $"/admin/users/edit/{site.Data.EditorUserId}");
        var icon = page.Locator(".zauber-ws-meta .rzi").First;
        await icon.WaitForAsync();
        Assert.Equal(18, await HeightAsync(icon), 0.5);
    }

    // ZA-1255: a role's sections are space-6 apart, a section the editor can't give in the secondary text (p04-f); the
    // Update roles boxes 40px apart, each box level with its name (p04-c); the Change password card a property card
    // (its row's space-5 top, p04-d)
    [Fact]
    public async Task ZA1255_the_users_checkboxes_and_panel_cards_measure_as_drawn()
    {
        var ct = TestContext.Current.CancellationToken;
        var role = await UsersData.CreateRoleAsync(site, "P7x managers",
            [Constants.Sections.ContentSection, Constants.Sections.MediaSection, Constants.Sections.UsersSection]);
        var user = await site.Data.CreateUserAsync("Pia Seven", "pia.seven@example.test", "P7x managers", ct);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900, signedIn: false);
            var page = await context.NewPageAsync();
            await AdminPage.SignInAsync(page, "pia.seven@example.test", SampleSite.Password);
            await AdminPage.GotoAsync(page, $"/admin/users/editrole/{role.Id}");
            var items = page.Locator(".zauber-users-sections .rz-checkbox");
            await items.First.WaitForAsync();
            var a = await BoxAsync(items.Nth(0).Locator(".rz-chkbox-label"));
            var b = await BoxAsync(items.Nth(1).Locator(".rz-chkbox-box"));
            Assert.Equal(24, b.X - (a.X + a.Width), 1.0);
            // The boxes on the "Sections" label's line (p04-f; the fix's first cut put them 8px low)
            var sectionsLabel = await BoxAsync(page.Locator("#roleSectionsLabel"));
            var firstBox = await BoxAsync(items.Nth(0).Locator(".rz-chkbox-box"));
            Assert.Equal(sectionsLabel.Y + sectionsLabel.Height / 2, firstBox.Y + firstBox.Height / 2, 2.0);
            var disabled = page.Locator(".zauber-users-sections .rz-checkbox[aria-disabled=true] .rz-chkbox-label").First;
            Assert.Equal(await TokenColourAsync(page, "--zauber-color-text-secondary"), await StyleAsync(disabled, "color"));

            await AdminPage.GotoAsync(page, $"/admin/users/edit/{user.Id}");
            await page.Locator(".zauber-ws-actions").GetByRole(AriaRole.Button, new() { Name = "Update roles" }).ClickAsync();
            var panel = await SidebarTree.PanelAsync(page);
            var boxes = panel.Locator(".rz-chkbox-box");
            await boxes.Nth(1).WaitForAsync();
            Assert.Equal(40, (await BoxAsync(boxes.Nth(1))).Y - (await BoxAsync(boxes.Nth(0))).Y, 1.0);
            var box = await BoxAsync(boxes.Nth(0));
            var name = await BoxAsync(panel.Locator(".rz-chkbox-label").Nth(0));
            Assert.Equal(box.Y + box.Height / 2, name.Y + name.Height / 2, 1.5);
            Assert.Equal("20px", await StyleAsync(panel.Locator(".zauber-tabcard .zauber-prop").First, "padding-top"));
        }
        finally
        {
            await UsersData.DeleteUserIfThereAsync(site, user.Id);
            await UsersData.DeleteRoleAsync(site, role.Id);
        }
    }

    // ZA-1256: a role's tab tools are small buttons (32px, p02-a, p04-f: 36px), and "User not found" shows person_off
    // (p11-c: search_off)
    [Fact]
    public async Task ZA1256_the_role_s_tab_tools_are_small_and_a_missing_user_is_person_off()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, $"/admin/users/editrole/{site.Data.EditorRoleId}");
        var addTab = page.Locator(".zauber-ws-tools").GetByRole(AriaRole.Button, new() { Name = "Add tab" });
        Assert.Equal(32, await HeightAsync(addTab), 0.5);

        await AdminPage.GotoAsync(page, $"/admin/users/edit/{Guid.NewGuid()}");
        await Assertions.Expect(page.Locator(".zauber-page-state .rzi").First).ToHaveTextAsync("person_off");
    }

    // ZA-1257: on a role's tab the first property has no Move up and the last no Move down (p02-a draws them disabled;
    // they were live and did nothing: dead UI, guide §2.1)
    [Fact]
    public async Task ZA1257_a_role_s_first_and_last_properties_cannot_move_past_the_ends()
    {
        var role = await UsersData.CreateRoleAsync(site, "P7x tabs", [], ("Profile", ["Company", "Phone", "Notes"]));
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/users/editrole/{role.Id}");
            await page.Locator(".zauber-ws-tabs [role=tab]").Filter(new() { HasText = "Profile" }).ClickAsync();
            var ups = page.Locator("[role=tabpanel]:not([hidden]) button:has(.rzi:text-is('keyboard_arrow_up'))");
            var downs = page.Locator("[role=tabpanel]:not([hidden]) button:has(.rzi:text-is('keyboard_arrow_down'))");
            await Assertions.Expect(ups).ToHaveCountAsync(3);
            await Assertions.Expect(ups.First).ToBeDisabledAsync();
            await Assertions.Expect(ups.Nth(1)).ToBeEnabledAsync();
            await Assertions.Expect(downs.Last).ToBeDisabledAsync();
            await Assertions.Expect(downs.First).ToBeEnabledAsync();
        }
        finally
        {
            await UsersData.DeleteRoleAsync(site, role.Id);
        }
    }

    private static Task<string> StyleAsync(ILocator element, string property) =>
        element.EvaluateAsync<string>("(e, p) => getComputedStyle(e).getPropertyValue(p)", property);

    private static async Task<LocatorBoundingBoxResult> BoxAsync(ILocator element)
    {
        await element.WaitForAsync();
        return await element.BoundingBoxAsync() ?? throw new InvalidOperationException("The element has no box");
    }

    private static async Task<double> HeightAsync(ILocator element) => (await BoxAsync(element)).Height;

    // A colour token as the browser resolves it (rgb()), in the page's theme
    private static Task<string> TokenColourAsync(IPage page, string token) => page.EvaluateAsync<string>(
        "t => { const e = document.createElement('span'); e.style.color = `var(${t})`; document.body.appendChild(e); " +
        "const c = getComputedStyle(e).color; e.remove(); return c; }", token);
}
