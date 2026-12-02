using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Core;
using ZauberCMS.Core.Languages;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Parameters;

namespace ZauberCMS.Admin.E2E;

/// <summary>
/// The account menu and "Your account" (UI redesign R2.10, guide §7.1, mock-ups shell/a08-*): the header's avatar opens
/// a menu (Your account, Sign out; at 768px and below the appearance toggle first), from the keyboard too, and gives
/// the focus back; "Your account" is a side panel in the one shell (R3.1) whose every form works: the name, the email
/// address by a link, the password with the current one, the admin language. A test that changes an account signs in
/// with a user of its own.
/// </summary>
public class AccountMenuTests(AdminSite site)
{
    private const string Avatar = ".rz-header [data-zauber-profile]";
    private const string Menu = ".rz-context-menu .zauber-account-menu";
    private const string MenuItems = Menu + " .rz-navigation-item-text";
    private const string Panel = "[data-zauber-panel]";

    // The menu has the focus and points at its active item (Radzen's aria-activedescendant): is it this one?
    private const string ActiveItemIs =
        "text => { const menu = document.activeElement?.closest('.zauber-account-menu'); " +
        "const id = menu?.getAttribute('aria-activedescendant'); const item = id ? document.getElementById(id) : null; " +
        "return !!item && item.textContent.includes(text); }";

    // The id of the menu's active item while it has the focus, else null
    private const string ActiveItem =
        "(() => document.activeElement?.closest('.zauber-account-menu')?.getAttribute('aria-activedescendant') ?? null)()";

    // The menu as the browser shows it: open, and its items' texts
    private static ILocator OpenMenu(IPage page) => page.Locator(Menu).Locator("visible=true");

    // Open and still: Radzen's popup fades and grows in, and is moved under the button once it has its width
    private static async Task MenuOpenedAsync(IPage page)
    {
        await Assertions.Expect(OpenMenu(page)).ToBeVisibleAsync();
        await page.WaitForFunctionAsync(
            "() => { const p = document.querySelector('.zauber-account-menu')?.closest('.rz-popup'); " +
            "return !!p && p.style.visibility !== 'hidden' && !p.getAnimations({ subtree: true }).some(a => a.playState === 'running'); }");
        await page.EvaluateAsync("() => new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)))");
    }

    [Fact]
    public async Task The_menu_opens_from_the_keyboard_and_Escape_gives_the_focus_back()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        var avatar = page.Locator(Avatar);
        // Named by what it shows first, the initials (Ada Admin), so a voice user can say it (WCAG 2.5.3)
        await Assertions.Expect(avatar).ToHaveAttributeAsync("aria-label", "AA, your account menu");
        await Assertions.Expect(avatar).ToHaveAttributeAsync("title", "Your account menu");
        await Assertions.Expect(avatar).ToHaveAttributeAsync("aria-expanded", "false");

        // The arrow key opens it (the menu button pattern), its first item focused
        await avatar.FocusAsync();
        await page.Keyboard.PressAsync("ArrowDown");
        await MenuOpenedAsync(page);
        await Assertions.Expect(avatar).ToHaveAttributeAsync("aria-expanded", "true");
        await Assertions.Expect(page.Locator(MenuItems)).ToHaveTextAsync(["Your account", "Sign out"]);
        await Assertions.Expect(page.Locator(Menu)).ToHaveAttributeAsync("aria-label", "Your account menu");
        await Assertions.Expect(page.Locator(Menu + " [role=separator]")).ToHaveCountAsync(1);
        await page.WaitForFunctionAsync(ActiveItemIs, "Your account");

        // Under the header, its end under the button's end (a08-a)
        var menu = await Box(page.Locator(".zauber-action-menu").Filter(new() { Has = page.Locator(".zauber-account-menu") }));
        var button = await Box(avatar);
        var header = await Box(page.Locator(".rz-header"));
        Assert.True(menu.Y >= header.Y + header.Height, $"The menu ({menu.Y}) is over the header ({header.Y + header.Height})");
        Assert.Equal(button.X + button.Width, menu.X + menu.Width, 1.5);

        // The arrows move through it; Escape closes it and the focus is back on the button
        await page.Keyboard.PressAsync("ArrowDown");
        await page.WaitForFunctionAsync(ActiveItemIs, "Sign out");
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(OpenMenu(page)).ToHaveCountAsync(0);
        await Assertions.Expect(avatar).ToBeFocusedAsync();
        await Assertions.Expect(avatar).ToHaveAttributeAsync("aria-expanded", "false");

        // Desktop: the appearance toggle is in the header, named by the theme it switches to (RV-22)
        var toggle = page.Locator(".rz-header .zauber-appearance-toggle");
        await Assertions.Expect(toggle).ToBeVisibleAsync();
        await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-label", "Switch to dark theme");
        await toggle.ClickAsync();
        await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("data-zauber-theme", "dark");
        await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-label", "Switch to light theme");
    }

    [Fact]
    public async Task Your_account_opens_its_panel_and_Close_gives_the_focus_back()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await OpenYourAccountAsync(page, keyboard: true);

        // The one shell: the title, the user's name as its sub line, the person icon; the first card's way to Users
        var panel = page.Locator(Panel);
        await Assertions.Expect(panel.Locator("h2")).ToHaveTextAsync("Your account");
        await Assertions.Expect(panel.Locator(".zauber-panel-subtitle")).ToHaveTextAsync(SampleSite.AdminName);
        await Assertions.Expect(panel.Locator(".zauber-panel-icon")).ToHaveCountAsync(1);
        await Assertions.Expect(panel.GetByRole(AriaRole.Button, new() { Name = "Open your page in Users" })).ToBeVisibleAsync();
        await Assertions.Expect(panel.Locator(".zauber-current-user-card")).ToHaveCountAsync(5);

        // Each field a row, its label in the label column beside the box (the one panel width)
        var label = await Box(panel.Locator("label[for=CurrentUserName]"));
        var box = await Box(panel.Locator("input[name=CurrentUserName]"));
        Assert.True(label.X + label.Width < box.X, "The name's label is beside its box");

        // Close, in the footer, closes it and the focus is back on the avatar
        await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Close", Exact = true }).ClickAsync();
        await Assertions.Expect(page.Locator(Panel)).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(Avatar)).ToBeFocusedAsync();
    }

    // ZA-740: the menu gives the focus back to the avatar as it closes (Radzen's restoreContextMenuFocus), a moment
    // after Your account's panel is drawn and has taken it, and the panel is handed over a round trip later (held here
    // until after the Escape): the Escape went to the avatar and the panel stayed open
    [Fact]
    public async Task ZA740_Escape_as_soon_as_Your_account_is_drawn_closes_it()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        var held = new HeldFrames("panelOpened");
        await page.RouteWebSocketAsync(new System.Text.RegularExpressions.Regex("/_blazor"), held.Route);
        await AdminPage.GotoAsync(page, "/admin/content");
        await AdminPage.WaitForLoadedAsync(page);
        await page.Locator(Avatar).ClickAsync();
        await MenuOpenedAsync(page);

        held.Reset();
        await page.Locator(MenuItems).Filter(new() { HasText = "Your account" }).ClickAsync();
        await held.Holding.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
        await page.Locator(Panel).WaitForAsync();
        // Radzen's call that gives the focus back comes just after the panel is drawn: past it, the focus is the panel's
        await page.EvaluateAsync("() => new Promise(r => setTimeout(r, 300))");
        Assert.True(await page.EvaluateAsync<bool>("() => !!document.activeElement?.closest('[data-zauber-panel]')"),
            "The focus is not in the panel");

        await page.Keyboard.PressAsync("Escape");
        held.Release();
        await Assertions.Expect(page.Locator(Panel)).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(Avatar)).ToBeFocusedAsync();
    }

    // ZA-747: the avatar's arrow keys were its script's, which comes an import and a round trip after the header is
    // drawn: pressed before it came, they were lost, and Enter or Space opened the menu in the window's corner (where
    // it goes is read by that script). The script is held here until after the key
    [Theory]
    [InlineData("ArrowDown")]
    [InlineData("Enter")]
    [InlineData("Space")]
    public async Task ZA747_the_avatar_s_keys_work_before_its_script_came(string key)
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        var script = await HeldScript.HoldAsync(page, "/Admin/Layout/UserProfile.");
        try
        {
            await AdminPage.GotoAsync(page, "/admin/content");
            var avatar = page.Locator(Avatar);
            await avatar.FocusAsync();
            await page.Keyboard.PressAsync(key);
            await page.EvaluateAsync("() => new Promise(r => setTimeout(r, 300))");
            script.Release();

            // Open, under the header, its end under the button's end
            await MenuOpenedAsync(page);
            await Assertions.Expect(avatar).ToHaveAttributeAsync("aria-expanded", "true");
            var menu = await Box(page.Locator(".zauber-action-menu").Filter(new() { Has = page.Locator(".zauber-account-menu") }));
            var button = await Box(avatar);
            var header = await Box(page.Locator(".rz-header"));
            Assert.True(menu.Y >= header.Y + header.Height, $"The menu ({menu.Y}) is over the header ({header.Y + header.Height})");
            Assert.Equal(button.X + button.Width, menu.X + menu.Width, 1.5);
        }
        finally
        {
            script.Release();
        }
    }

    [Fact]
    public async Task At_390_the_appearance_toggle_is_the_menu_s_first_item()
    {
        await using var context = await site.NewContextAsync(390, 844);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");

        // The header hides its toggle: the menu has it, first, 44px rows, a hairline between every two
        await Assertions.Expect(page.Locator(".rz-header .zauber-appearance-toggle")).ToBeHiddenAsync();
        await page.Locator(Avatar).ClickAsync();
        await Assertions.Expect(page.Locator(MenuItems)).ToHaveTextAsync(["Switch to dark theme", "Your account", "Sign out"]);
        await Assertions.Expect(page.Locator(Menu + " [role=separator]")).ToHaveCountAsync(2);
        Assert.True((await Box(page.Locator(Menu + " .rz-navigation-item-link").First)).Height >= 44);

        // It switches the theme, and names the other one next time
        await page.Locator(MenuItems).First.ClickAsync();
        await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("data-zauber-theme", "dark");
        await page.Locator(Avatar).ClickAsync();
        await Assertions.Expect(page.Locator(MenuItems).First).ToHaveTextAsync("Switch to light theme");
        await page.Locator(MenuItems).First.ClickAsync();
        await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("data-zauber-theme", "light");

        // Your account is a full-screen sheet whose rows stack: the label over its box (a08-e)
        await OpenYourAccountAsync(page, keyboard: false);
        var label = await Box(page.Locator(Panel + " label[for=CurrentUserName]"));
        var box = await Box(page.Locator(Panel + " input[name=CurrentUserName]"));
        Assert.True(label.Y + label.Height <= box.Y, "The name's label is over its box at 390");
        Assert.Equal(390, (await Box(page.Locator(".zauber-panel-sheet"))).Width, 0.5);
    }

    [Fact]
    public async Task The_panel_changes_the_name_the_email_address_and_the_password()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = await site.Data.CreateUserAsync("Nina Name", "nina@example.test", Constants.Roles.EditorRoleName, ct);
        await using var context = await site.NewContextAsync(1440, 900, signedIn: false);
        var page = await context.NewPageAsync();
        await AdminPage.SignInAsync(page, "nina@example.test", SampleSite.Password);
        await OpenYourAccountAsync(page, keyboard: false);
        var panel = page.Locator(Panel);

        // An editor has no Users section: no way to their page there
        await Assertions.Expect(panel.GetByRole(AriaRole.Button, new() { Name = "Open your page in Users" })).ToHaveCountAsync(0);

        // The name: saved, said under the box, and the panel's sub line and the avatar follow
        await panel.Locator("input[name=CurrentUserName]").FillAsync("Nina Newname");
        await panel.GetByRole(AriaRole.Button, new() { Name = "Save name" }).ClickAsync();
        await Assertions.Expect(panel.Locator(".zauber-current-user-note")).ToContainTextAsync("Your name was changed.");
        await Assertions.Expect(panel.Locator(".zauber-panel-subtitle")).ToHaveTextAsync("Nina Newname");
        await Assertions.Expect(page.Locator(Avatar + " .zauber-avatar")).ToHaveTextAsync("NN");

        // ZA-717: the button's name holds the initials it shows (WCAG 2.5.3, axe label-content-name-mismatch: "NN"
        // was not in "Your account menu")
        await Assertions.Expect(page.Locator(Avatar)).ToHaveAttributeAsync("aria-label", "NN, your account menu");
        var header = await AxeReport.RunAsync(page.Locator(".rz-header"));
        Assert.True(header.Count == 0, "The header: " + Describe(header));

        // The email address: a link to the new one, the line naming it, both boxes cleared (a08-c)
        var sentBefore = FakeEmailProvider.Sent.Count(e => e.To == "nina.new@example.test");
        await panel.Locator("input[name=NewEmail]").FillAsync("nina.new@example.test");
        await panel.Locator("input[name=EmailCurrentPassword]").FillAsync(SampleSite.Password);
        await panel.GetByRole(AriaRole.Button, new() { Name = "Send the link" }).ClickAsync();
        var sent = panel.Locator(".zauber-current-user-note").Filter(new() { HasText = "A link was sent to" });
        await Assertions.Expect(sent).ToContainTextAsync("A link was sent to nina.new@example.test. Your address changes when you open it.");
        await Assertions.Expect(sent.Locator("strong")).ToHaveTextAsync("nina.new@example.test");
        await Assertions.Expect(panel.Locator("input[name=NewEmail]")).ToHaveValueAsync("");
        await Assertions.Expect(panel.Locator("input[name=EmailCurrentPassword]")).ToHaveValueAsync("");
        Assert.Equal(sentBefore + 1, FakeEmailProvider.Sent.Count(e => e.To == "nina.new@example.test"));

        // The password, refused: the summary, the message under the current one, which is cleared and focused (a08-d)
        await panel.Locator("input[name=CurrentPassword]").FillAsync("Not-the-passw0rd");
        await panel.Locator("input[name=NewPassword]").FillAsync("Nina-Passw0rd-2");
        await panel.Locator("input[name=ConfirmPassword]").FillAsync("Nina-Passw0rd-2");
        await panel.GetByRole(AriaRole.Button, new() { Name = "Change password" }).ClickAsync();
        await Assertions.Expect(panel.Locator(".zauber-form-errors")).ToContainTextAsync("One field needs correcting before this can be saved.");
        await Assertions.Expect(panel.Locator("input[name=CurrentPassword]")).ToHaveValueAsync("");
        await Assertions.Expect(panel.Locator("input[name=CurrentPassword]")).ToBeFocusedAsync();
        await Assertions.Expect(panel.Locator("input[name=CurrentPassword]")).ToHaveAttributeAsync("aria-invalid", "true");

        // And with the current one: changed, the page loaded again with the sign-in renewed, still signed in
        await panel.Locator("input[name=CurrentPassword]").FillAsync(SampleSite.Password);
        await page.EvaluateAsync("() => { window.zauberBeforeReload = true; }");
        await panel.GetByRole(AriaRole.Button, new() { Name = "Change password" }).ClickAsync();
        await page.WaitForFunctionAsync("() => !window.zauberBeforeReload && document.readyState === 'complete'");
        await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath.StartsWith("/admin", StringComparison.Ordinal));
        await AdminPage.WaitForShellAsync(page);
        using var scope = site.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<ZauberCMS.Core.Membership.Models.User>>();
        var saved = await userManager.FindByIdAsync(user.Id.ToString());
        Assert.NotNull(saved);
        Assert.Equal("Nina Newname", saved.UserName);
        Assert.True(await userManager.CheckPasswordAsync(saved, "Nina-Passw0rd-2"));
    }

    [Fact]
    public async Task Change_admin_language_and_sign_out()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = await site.Data.CreateUserAsync("Lena Lang", "lena@example.test", Constants.Roles.EditorRoleName, ct);
        await using var context = await site.NewContextAsync(1440, 900, signedIn: false);
        var page = await context.NewPageAsync();
        await AdminPage.SignInAsync(page, "lena@example.test", SampleSite.Password);
        await OpenYourAccountAsync(page, keyboard: false);
        var panel = page.Locator(Panel);

        // Save language is off, and says why, until another language is picked
        var save = panel.GetByRole(AriaRole.Button, new() { Name = "Save language" });
        await Assertions.Expect(save).ToBeDisabledAsync();
        await Assertions.Expect(save).ToHaveAttributeAsync("title", "Choose another language to save it");
        var dropdown = panel.Locator(".zauber-current-user-card .rz-dropdown").Last;
        var before = (await dropdown.Locator(".rz-dropdown-label").TextContentAsync())?.Trim();
        await dropdown.ClickAsync();
        var other = page.Locator(".rz-dropdown-item:visible").Filter(new() { HasNotText = before ?? "" }).First;
        var picked = (await other.TextContentAsync())?.Trim();
        await other.ClickAsync();
        await Assertions.Expect(save).ToBeEnabledAsync();
        await Assertions.Expect(save).Not.ToHaveAttributeAsync("title", new System.Text.RegularExpressions.Regex("."));

        // Saved, and the admin starts again in it (a full load: the panel is gone)
        await save.ClickAsync();
        await Assertions.Expect(page.Locator(Panel)).ToHaveCountAsync(0);
        await AdminPage.WaitForShellAsync(page);
        using (var scope = site.Services.CreateScope())
        {
            var membership = scope.ServiceProvider.GetRequiredService<IMembershipService>();
            var saved = await membership.GetUserAsync(new GetUserParameters { Id = user.Id, Cached = false }, ct);
            Assert.NotNull(saved);
            Assert.False(string.IsNullOrEmpty(saved.GetAdminLanguage()), $"The admin language was not saved (picked {picked})");
        }

        // The panel shows the language saved, and Save is off again
        await OpenYourAccountAsync(page, keyboard: false);
        await Assertions.Expect(page.Locator(Panel + " .zauber-current-user-card .rz-dropdown-label").Last).ToHaveTextAsync(picked ?? "");
        await Assertions.Expect(page.Locator(Panel).GetByRole(AriaRole.Button, new() { Name = "Save language" })).ToBeDisabledAsync();
        await page.Locator(Panel + " .bm-close").ClickAsync();

        // Sign out: the sign-in cookie is gone, so the admin asks for it again. The sign-out page posts its form as it
        // loads: wait for where the post lands, or going on cancels it before its cookie is deleted (ZA-733)
        await page.Locator(Avatar).ClickAsync();
        await page.Locator(MenuItems).Last.ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath == "/");
        await page.GotoAsync("/admin/content");
        await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath.StartsWith("/Account/Login", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ZA734_the_menu_stays_under_the_button_however_late_radzen_places_it()
    {
        await using var context = await site.NewContextAsync(390, 844);
        // The page's clock, so the test can be late without waiting; it runs as the real one meanwhile
        await context.Clock.InstallAsync();
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await AdminPage.WaitForLoadedAsync(page);
        await page.Locator(Avatar).ClickAsync();
        await MenuOpenedAsync(page);
        const string offBy =
            "() => { const p = document.querySelector('.zauber-account-menu')?.closest('.rz-popup'); " +
            "const b = document.querySelector('.rz-header [data-zauber-profile]'); " +
            "return Math.abs(p.getBoundingClientRect().right - b.getBoundingClientRect().right); }";
        await page.WaitForFunctionAsync($"() => ({offBy})() <= 1.5");

        // Seconds later Radzen places the open popup again (a slow circuit's round trip), at the button's start, as
        // it does: its end goes back under the button's end
        await page.Clock.FastForwardAsync(3000);
        await page.EvaluateAsync("() => { const p = document.querySelector('.zauber-account-menu').closest('.rz-popup'); " +
                                 "p.style.left = '0px'; }");
        // (The popup's place is read from its style: it moves there with a transition)
        await page.WaitForFunctionAsync(
            "() => { const p = document.querySelector('.zauber-account-menu').closest('.rz-popup'); " +
            "const b = document.querySelector('.rz-header [data-zauber-profile]'); " +
            "return Math.abs(parseFloat(p.style.left) + p.offsetWidth - b.getBoundingClientRect().right) <= 1.5; }",
            null, new() { Timeout = 5000 });
    }

    [Fact]
    public async Task ZA736_the_panel_s_sub_line_is_the_saved_name_not_one_being_typed()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = await site.Data.CreateUserAsync("Uma Unsaved", "uma@example.test", Constants.Roles.AdminRoleName, ct);
        await using var context = await site.NewContextAsync(1440, 900, signedIn: false);
        var page = await context.NewPageAsync();
        await AdminPage.SignInAsync(page, "uma@example.test", SampleSite.Password);
        await AdminPage.GotoAsync(page, $"/admin/users/edit/{user.Id}");

        // A new name typed on your own page in Users, not saved, then Change password (your account's panel)
        var name = page.Locator("input[name=Name]");
        await name.WaitForAsync();
        await name.FillAsync("Uma Typed");
        // Change password… in your own page's Actions opens Your account (R7.7, p11-a)
        await page.Locator(".zauber-ws-actions [data-zauber-actions]").ClickAsync();
        await page.Locator(".rz-context-menu .rz-navigation-item-text").GetByText("Change password…", new() { Exact = true }).ClickAsync();
        await page.Locator(Panel + " input[name=CurrentUserName]").WaitForAsync();

        // The sub line is the name saved, as the panel's Name box is
        await Assertions.Expect(page.Locator(Panel + " .zauber-panel-subtitle")).ToHaveTextAsync("Uma Unsaved");
        await Assertions.Expect(page.Locator(Panel + " input[name=CurrentUserName]")).ToHaveValueAsync("Uma Unsaved");
    }

    [Fact]
    public async Task ZA737_each_form_s_status_region_is_there_before_what_it_says()
    {
        var ct = TestContext.Current.CancellationToken;
        await site.Data.CreateUserAsync("Sol Status", "sol@example.test", Constants.Roles.EditorRoleName, ct);
        await using var context = await site.NewContextAsync(1440, 900, signedIn: false);
        var page = await context.NewPageAsync();
        await AdminPage.SignInAsync(page, "sol@example.test", SampleSite.Password);
        await OpenYourAccountAsync(page, keyboard: false);
        var panel = page.Locator(Panel);

        // A live region that arrives holding its text is often not read out: each form's is there, empty, from the start
        var regions = panel.Locator(".zauber-current-user-card form [role=status]");
        await Assertions.Expect(regions).ToHaveCountAsync(3);
        foreach (var region in await regions.AllAsync())
        {
            await Assertions.Expect(region).ToBeEmptyAsync();
        }

        // Saved: the name's region says so, the same element filled
        var nameRegion = panel.Locator("[role=region][aria-labelledby=current-user-name] [role=status]");
        var before = await nameRegion.ElementHandleAsync();
        await panel.Locator("input[name=CurrentUserName]").FillAsync("Sol Stated");
        await panel.GetByRole(AriaRole.Button, new() { Name = "Save name" }).ClickAsync();
        await Assertions.Expect(nameRegion).ToContainTextAsync("Your name was changed.");
        Assert.True(await before.EvaluateAsync<bool>("e => e.isConnected && e.textContent.includes('Your name was changed.')"),
            "The status region was replaced, not filled");
    }

    [Theory]
    [InlineData(1440, false)]
    [InlineData(1440, true)]
    [InlineData(390, false)]
    [InlineData(390, true)]
    public async Task Axe_finds_nothing_with_the_menu_or_the_panel_open(int width, bool dark)
    {
        await using var context = await site.NewContextAsync(width, width == 390 ? 844 : 900, dark: dark);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await AdminPage.WaitForLoadedAsync(page);

        await page.Locator(Avatar).ClickAsync();
        await MenuOpenedAsync(page);
        var menu = await AxeReport.RunAsync(page);
        Assert.True(menu.Count == 0, "The menu:\n" + Describe(menu));
        await page.Keyboard.PressAsync("Escape");

        await OpenYourAccountAsync(page, keyboard: false);
        var panel = await AxeReport.RunAsync(page);
        Assert.True(panel.Count == 0, "Your account:\n" + Describe(panel));
    }

    /// <summary>
    /// ZA-743: the desktop menu's rows are 32px, as <c>shell/a08-a</c> draws them (guide §6.13); 44px at 768px and
    /// below stays (R2.10). Radzen's context-menu padding made them 36px.
    /// </summary>
    [Fact]
    public async Task ZA743_the_menu_s_rows_are_32px_on_a_desktop()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await page.Locator(Avatar).ClickAsync();
        await MenuOpenedAsync(page);
        var heights = await OpenMenu(page).EvaluateAsync<int[]>(
            "m => [...m.querySelectorAll('.rz-navigation-item-link')].map(e => e.offsetHeight)");
        Assert.Equal([32, 32], heights);
    }

    /// <summary>
    /// ZA-742: at 768px and below the panel's footer buttons are 44px targets (guide §10; <c>shell/a08-e</c>,
    /// <c>a08-f</c>); they were the desktop's 36px. On a desktop they stay 36px (md).
    /// </summary>
    [Theory]
    [InlineData(390, 44)]
    [InlineData(1440, 36)]
    public async Task ZA742_the_panel_s_footer_Close_is_a_44px_target_at_390(int width, int height)
    {
        await using var context = await site.NewContextAsync(width, width == 390 ? 844 : 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await OpenYourAccountAsync(page, keyboard: false);
        var close = page.Locator(Panel + " .zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Close", Exact = true });
        Assert.Equal(height, (await Box(close)).Height, 0.5);
    }

    /// <summary>
    /// ZA-744: a card's fields and button sit where <c>shell/a08-b</c> puts them: its body is space-2 over and under,
    /// the first field a further space-5 down (28px from the card's top or its head's hairline), and the form's button
    /// space-5 over the body's space-2 (28px from the card's foot). The first field sat 24px down and the button 20px
    /// from the foot, so each card was 12px short. Every card that is a form, at both widths.
    /// </summary>
    [Theory]
    [InlineData(1440)]
    [InlineData(390)]
    public async Task ZA744_a_card_s_first_field_and_its_button_sit_28px_in_from_its_edges(int width)
    {
        await using var context = await site.NewContextAsync(width, width == 390 ? 844 : 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await OpenYourAccountAsync(page, keyboard: false);

        // For each card body: how far its first field (the row's content) is below its top, and how far its button's
        // foot is above its foot
        var gaps = await page.Locator(Panel).EvaluateAsync<double[][]>("""
            p => [...p.querySelectorAll('.zauber-current-user-card > .zauber-box-body:not(.is-padded)')].map(b => {
              const body = b.getBoundingClientRect();
              const field = b.querySelector('.zauber-prop-label').getBoundingClientRect();
              const buttons = b.querySelectorAll('.zauber-current-user-actions .rz-button');
              const button = buttons[buttons.length - 1].getBoundingClientRect();
              return [field.top - body.top, body.bottom - button.bottom];
            })
            """);
        Assert.Equal(4, gaps.Length);
        Assert.All(gaps, gap =>
        {
            Assert.Equal(28, gap[0], 0.5);
            Assert.Equal(28, gap[1], 0.5);
        });
    }

    /// <summary>
    /// ZA-744: a refused form's error summary sits where <c>shell/a08-d</c> puts it, 28px below the card's head (the
    /// body's space-2 and the summary's space-5), with its first field space-4 under it. It sat 24px down.
    /// </summary>
    [Fact]
    public async Task ZA744_a_refused_form_s_summary_sits_28px_below_the_card_s_head()
    {
        var screen = Snapshots.Screens.All.Single(s => s.FileName == "A08-password-refused");
        await using var context = await site.NewContextAsync(1440, 900, signedIn: screen.SignedIn);
        var page = await context.NewPageAsync();
        await page.GotoAsync(screen.Path(site.Data));
        await screen.Prepare(page, site.Data);

        var gaps = await page.Locator(Panel + " .zauber-form-errors").EvaluateAsync<double[]>("""
            s => {
              const body = s.closest('.zauber-box-body').getBoundingClientRect();
              const summary = s.getBoundingClientRect();
              const field = s.parentElement.querySelector('.zauber-prop-label').getBoundingClientRect();
              return [summary.top - body.top, field.top - summary.bottom];
            }
            """);
        Assert.Equal(28, gaps[0], 0.5);
        Assert.Equal(16, gaps[1], 0.5);
    }

    private static async Task OpenYourAccountAsync(IPage page, bool keyboard)
    {
        var avatar = page.Locator(Avatar);
        if (keyboard)
        {
            await avatar.FocusAsync();
            await page.Keyboard.PressAsync("ArrowDown");
            await MenuOpenedAsync(page);
            // The menu has the focus and an active item (Radzen sets it a round trip after it opens)
            await page.WaitForFunctionAsync(ActiveItem + " != null");
            // The items' order depends on the width: the active item is Your account before Enter
            for (var i = 0; i < 3 && !await page.EvaluateAsync<bool>(ActiveItemIs, "Your account"); i++)
            {
                var before = await page.EvaluateAsync<string?>(ActiveItem);
                await page.Keyboard.PressAsync("ArrowDown");
                await page.WaitForFunctionAsync($"before => ({ActiveItem}) !== before", before);
            }

            await page.Keyboard.PressAsync("Enter");
        }
        else
        {
            await avatar.ClickAsync();
            await page.Locator(MenuItems).Filter(new() { HasText = "Your account" }).ClickAsync();
        }

        await Assertions.Expect(page.Locator(Panel)).ToHaveCountAsync(1);
        await page.Locator(Panel + " input[name=CurrentUserName]").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
        await AdminPage.AssertNoErrorAsync(page);
    }

    private static async Task<LocatorBoundingBoxResult> Box(ILocator locator) =>
        await locator.BoundingBoxAsync() ?? throw new InvalidOperationException("The element is not drawn.");

    private static string Describe(List<AxeViolation> violations) => string.Join("\n", violations.Select(v =>
        $"{v.Rule} ({v.Impact}): {v.Help}\n  " + string.Join("\n  ", v.Nodes.Select(n => $"{n.Target} {n.Html}"))));
}
