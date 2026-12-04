using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Data.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Settings;
using Constants = ZauberCMS.Core.Constants;

namespace ZauberCMS.Admin.E2E;

/// <summary>
/// Account pages (J01–J04) and site fallback pages (J08) — UI redesign R8.4 (RV-11, RV-44).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class AccountTests(AdminSite site)
{
    [Fact]
    public async Task Sign_in_wrong_password_then_right()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var email = $"signin-{suffix}@example.test";
        await site.Data.CreateUserAsync($"Sign In {suffix}", email, Constants.Roles.EditorRoleName,
            TestContext.Current.CancellationToken);

        await using var context = await site.NewContextAsync(1440, 900, signedIn: false);
        var page = await context.NewPageAsync();
        await page.GotoAsync("/Account/Login");

        // Split layout, brand mark, heading, site name lede, unchecked Remember me (s11-b / s11-d)
        await Assertions.Expect(page.Locator(".zauber-account-art img")).ToHaveAttributeAsync("alt", "");
        await Assertions.Expect(page.Locator("h1.zauber-page-title")).ToHaveTextAsync("Log in");
        await Assertions.Expect(page.Locator(".zauber-account-lede")).ToHaveTextAsync(SampleSite.SiteName);
        await Assertions.Expect(page.Locator("input[type=checkbox]")).Not.ToBeCheckedAsync();

        // Wrong password marks both Email and Password aria-invalid and points aria-describedby at the alert (s11-c)
        await page.Locator("#email").FillAsync(email);
        await page.Locator("#password").FillAsync("Wrong-Passw0rd!");
        await page.Locator("button[type=submit]").ClickAsync();

        var alert = page.Locator("#login-alert");
        await Assertions.Expect(alert).ToBeVisibleAsync();
        await Assertions.Expect(alert).ToContainTextAsync("The email or password is wrong. Check them and try again.");
        await Assertions.Expect(page.Locator("#email")).ToHaveValueAsync(email);
        await Assertions.Expect(page.Locator("#password")).ToHaveValueAsync("");
        await Assertions.Expect(page.Locator("#email")).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(page.Locator("#password")).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(page.Locator("#email")).ToHaveAttributeAsync("aria-describedby", "login-alert");
        await Assertions.Expect(page.Locator("#password")).ToHaveAttributeAsync("aria-describedby", "login-alert");

        // Now sign in with the right password
        await page.Locator("#password").FillAsync(SampleSite.Password);
        await page.Locator("button[type=submit]").ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath.StartsWith("/admin", StringComparison.Ordinal));
        await AdminPage.WaitForShellAsync(page);

        // Already signed in on /Account/Login keeps h1, site name lede, warning, and Log out link (s11-h)
        await page.GotoAsync("/Account/Login");
        await Assertions.Expect(page.Locator("h1.zauber-page-title")).ToHaveTextAsync("Log in");
        await Assertions.Expect(page.Locator(".zauber-account-lede")).ToHaveTextAsync(SampleSite.SiteName);
        await Assertions.Expect(page.Locator(".zauber-alert-warning")).ToContainTextAsync("You are already logged in.");
        var logoutLink = page.GetByRole(AriaRole.Link, new() { Name = "Log out" });
        await Assertions.Expect(logoutLink).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("form")).ToHaveCountAsync(0);
        // ZA-1481: standalone "Log out" link meets 44px touch target height (WCAG 2.5.8 & guide §10)
        var logoutBox = (await logoutLink.BoundingBoxAsync())!;
        Assert.True(logoutBox.Height >= 44, $"Expected Log out link height >= 44px, got {logoutBox.Height}px");
    }

    [Fact]
    public async Task Forgot_password_sends_link()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var email = $"reset-{suffix}@example.test";
        await site.Data.CreateUserAsync($"Reset User {suffix}", email, Constants.Roles.EditorRoleName,
            TestContext.Current.CancellationToken);

        await using var context = await site.NewContextAsync(1440, 900, signedIn: false);
        var page = await context.NewPageAsync();
        await page.GotoAsync("/Account/ForgotPassword");

        await Assertions.Expect(page.Locator("h1.zauber-page-title")).ToHaveTextAsync("Forgot your password?");
        await Assertions.Expect(page.Locator(".zauber-account-lede")).ToContainTextAsync("Enter the email address of your account.");
        await page.Locator("#email").FillAsync(email);
        await page.GetByRole(AriaRole.Button, new() { Name = "Send reset link" }).ClickAsync();

        // Confirmation state: success status + back link, no form (j02-b)
        await Assertions.Expect(page.Locator(".zauber-alert-success")).ToContainTextAsync(
            "If the email matches an account, a password reset link has been sent.");
        await Assertions.Expect(page.Locator("form")).ToHaveCountAsync(0);
        await Assertions.Expect(page.GetByRole(AriaRole.Link, new() { Name = "Back to log in" })).ToBeVisibleAsync();

        // Extract the reset URL from FakeEmailProvider
        var sent = FakeEmailProvider.Sent.LastOrDefault(m => string.Equals(m.To, email, StringComparison.OrdinalIgnoreCase));
        Assert.NotNull(sent);
        var linkMatch = Regex.Match(sent.Body, @"href=['""](?<url>[^'""]+/Account/ResetPassword[^'""]+)['""]", RegexOptions.IgnoreCase);
        Assert.True(linkMatch.Success, $"No reset link found in email body: {sent.Body}");
        var resetUrl = System.Net.WebUtility.HtmlDecode(linkMatch.Groups["url"].Value);

        // Open the reset link: pre-filled email, New password + Confirm password with no placeholders (j02-c)
        await page.GotoAsync(resetUrl);
        await Assertions.Expect(page.Locator("h1.zauber-page-title")).ToHaveTextAsync("Reset your password");
        await Assertions.Expect(page.Locator("#email")).ToHaveValueAsync(email);
        await Assertions.Expect(page.Locator("#password")).Not.ToHaveAttributeAsync("placeholder", new Regex(".+"));
        await Assertions.Expect(page.Locator("#confirm-password")).Not.ToHaveAttributeAsync("placeholder", new Regex(".+"));

        // Refused post: mismatched confirm password shows summary + field error and clears both boxes (j02-d)
        await page.Locator("#password").FillAsync("New-Passw0rd-1!");
        await page.Locator("#confirm-password").FillAsync("Different-Passw0rd-2!");
        await page.GetByRole(AriaRole.Button, new() { Name = "Reset password" }).ClickAsync();
        await Assertions.Expect(page.Locator("#confirm-password")).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(page.Locator("#confirm-password-error")).ToContainTextAsync("The password and confirmation password do not match.");
        await Assertions.Expect(page.Locator("#password")).ToHaveValueAsync("");
        await Assertions.Expect(page.Locator("#confirm-password")).ToHaveValueAsync("");

        // Valid reset succeeds and hides the form (j02-e)
        const string newPassword = "Updated-Passw0rd-9!";
        await page.Locator("#password").FillAsync(newPassword);
        await page.Locator("#confirm-password").FillAsync(newPassword);
        await page.GetByRole(AriaRole.Button, new() { Name = "Reset password" }).ClickAsync();

        var done = page.Locator(".zauber-alert-success");
        await Assertions.Expect(done).ToContainTextAsync("Your password has been reset. Log in with your new password.");
        await Assertions.Expect(page.Locator("form")).ToHaveCountAsync(0);

        // Sign in with the new password
        await done.GetByRole(AriaRole.Link, new() { Name = "Log in" }).ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath.Equals("/Account/Login", StringComparison.OrdinalIgnoreCase));
        await page.Locator("#email").FillAsync(email);
        await page.Locator("#password").FillAsync(newPassword);
        await page.Locator("button[type=submit]").ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath.StartsWith("/admin", StringComparison.Ordinal));

        // Missing or invalid code shows error, Ask for a new link, Back to log in, and no form (j02-f)
        await page.GotoAsync("/Account/ResetPassword");
        await Assertions.Expect(page.Locator(".zauber-alert-error")).ToContainTextAsync("The reset link is not complete. Ask for a new one.");
        await Assertions.Expect(page.Locator("form")).ToHaveCountAsync(0);
        await Assertions.Expect(page.GetByRole(AriaRole.Link, new() { Name = "Ask for a new link" })).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByRole(AriaRole.Link, new() { Name = "Back to log in" })).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Show_password_toggles_type()
    {
        // 1. Login page (desktop 1440)
        await using (var context = await site.NewContextAsync(1440, 900, signedIn: false))
        {
            var page = await context.NewPageAsync();
            await page.GotoAsync("/Account/Login");

            var input = page.Locator("#password");
            var toggle = page.Locator(".zauber-account-pw button[aria-controls=\"password\"]");
            await Assertions.Expect(toggle).ToBeVisibleAsync();
            await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-label", "Show password");
            await Assertions.Expect(toggle).ToHaveAttributeAsync("title", "Show password");
            await Assertions.Expect(input).ToHaveAttributeAsync("type", "password");

            await input.FillAsync("Visible-Passw0rd");
            await toggle.ClickAsync();
            await Assertions.Expect(input).ToHaveAttributeAsync("type", "text");
            await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-label", "Hide password");
            await Assertions.Expect(toggle).ToHaveAttributeAsync("title", "Hide password");
            await Assertions.Expect(toggle.Locator(".rzi")).ToHaveTextAsync("visibility_off");

            await toggle.ClickAsync();
            await Assertions.Expect(input).ToHaveAttributeAsync("type", "password");
            await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-label", "Show password");
            await Assertions.Expect(toggle.Locator(".rzi")).ToHaveTextAsync("visibility");

            // 2. Both password fields on ResetPassword
            await page.GotoAsync("/Account/ResetPassword?code=dGVzdC1jb2Rl&email=ada@example.test");
            foreach (var id in new[] { "password", "confirm-password" })
            {
                var box = page.Locator($"#{id}");
                var btn = page.Locator($".zauber-account-pw button[aria-controls=\"{id}\"]");
                await Assertions.Expect(btn).ToBeVisibleAsync();
                await btn.ClickAsync();
                await Assertions.Expect(box).ToHaveAttributeAsync("type", "text");
                await Assertions.Expect(btn).ToHaveAttributeAsync("aria-label", "Hide password");
                await btn.ClickAsync();
                await Assertions.Expect(box).ToHaveAttributeAsync("type", "password");
            }
        }

        // 3. Mobile 390px: art hidden, toggle is a 44x44 target (s11-g)
        await using (var mobileContext = await site.NewContextAsync(390, 844, signedIn: false))
        {
            var mobile = await mobileContext.NewPageAsync();
            await mobile.GotoAsync("/Account/Login");
            await Assertions.Expect(mobile.Locator(".zauber-account-art")).ToBeHiddenAsync();
            var toggle = mobile.Locator(".zauber-account-pw button[aria-controls=\"password\"]");
            await Assertions.Expect(toggle).ToBeVisibleAsync();
            var box = (await toggle.BoundingBoxAsync())!;
            Assert.True(box.Width >= 44 && box.Height >= 44, $"Expected >= 44x44 toggle on mobile, got {box.Width}x{box.Height}");
        }

        // 4. Without JavaScript: no dead toggle button is rendered (RV-11, RV-44)
        await using (var noJsContext = await site.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = site.BaseUrl,
            JavaScriptEnabled = false,
            ViewportSize = new ViewportSize { Width = 1440, Height = 900 }
        }))
        {
            var noJsPage = await noJsContext.NewPageAsync();
            await noJsPage.GotoAsync("/Account/Login");
            await Assertions.Expect(noJsPage.Locator("#password")).ToBeVisibleAsync();
            await Assertions.Expect(noJsPage.Locator(".zauber-account-pw button")).ToHaveCountAsync(0);
        }

        // 5. ZA-1480: arriving on /Account/Login via a normal link from a public front-end page (non-BlankLayout)
        // and then navigating to /Account/Register still runs account-password.js, injects the toggle exactly once,
        // toggles on a single click, and never double-binds enhancedload on window.load.
        await WithRegistrationOpenAsync(async () =>
        {
            await using var navContext = await site.NewContextAsync(1440, 900, signedIn: false);
            var navPage = await navContext.NewPageAsync();
            await navPage.AddInitScriptAsync("""
                (() => {
                    window.__zauberEnhancedBindings = 0;
                    const origDefine = Object.defineProperty;
                    let blazorVal;
                    Object.defineProperty(window, 'Blazor', {
                        configurable: true,
                        get() { return blazorVal; },
                        set(v) {
                            if (v && typeof v.addEventListener === 'function' && !v.__zauberWrapped) {
                                const origAdd = v.addEventListener.bind(v);
                                v.addEventListener = function (type, listener, opts) {
                                    if (type === 'enhancedload') { window.__zauberEnhancedBindings++; }
                                    return origAdd(type, listener, opts);
                                };
                                v.__zauberWrapped = true;
                            }
                            blazorVal = v;
                        }
                    });
                })();
                """);

            await navPage.GotoAsync("/e2e-public-page");
            await navPage.GetByRole(AriaRole.Link, new() { Name = "Log in from public page" }).ClickAsync();
            await AdminPage.WaitForUrlAsync(navPage, url => new Uri(url).AbsolutePath.Equals("/Account/Login", StringComparison.OrdinalIgnoreCase));

            var loginToggles = navPage.Locator(".zauber-account-pw button[aria-controls=\"password\"]");
            await Assertions.Expect(loginToggles).ToHaveCountAsync(1);
            await loginToggles.ClickAsync();
            await Assertions.Expect(navPage.Locator("#password")).ToHaveAttributeAsync("type", "text");

            // Account-password.js binds enhancedload at most once (even after window load fires)
            var bindings = await navPage.EvaluateAsync<int>("() => window.__zauberEnhancedBindings");
            Assert.True(bindings <= 1, $"Expected enhancedload bound at most once, got {bindings}");

            await navPage.GetByRole(AriaRole.Link, new() { Name = "Register as a new user" }).ClickAsync();
            await AdminPage.WaitForUrlAsync(navPage, url => new Uri(url).AbsolutePath.Equals("/Account/Register", StringComparison.OrdinalIgnoreCase));
            var regToggles = navPage.Locator(".zauber-account-pw button[aria-controls=\"password\"]");
            await Assertions.Expect(regToggles).ToHaveCountAsync(1);
            await regToggles.ClickAsync();
            await Assertions.Expect(navPage.Locator("#password")).ToHaveAttributeAsync("type", "text");
        });
    }

    // ZA-1482: SSR account and fallback pages follow prefers-color-scheme: dark when no ZauberAdminTheme cookie is set,
    // and honour an explicit light cookie over system dark (matching the installer).
    [Fact]
    public async Task Account_pages_follow_system_dark_scheme_without_cookie()
    {
        // System dark, NO ZauberAdminTheme cookie -> dark theme
        await using (var darkNoCookie = await site.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = site.BaseUrl,
            ViewportSize = new ViewportSize { Width = 1440, Height = 900 },
            ColorScheme = ColorScheme.Dark,
            ReducedMotion = ReducedMotion.Reduce
        }))
        {
            var page = await darkNoCookie.NewPageAsync();
            await page.GotoAsync("/Account/Login");
            Assert.Null(await page.Locator("html").GetAttributeAsync("data-zauber-theme"));
            Assert.Equal("rgb(9, 9, 11)",
                await page.EvaluateAsync<string>("() => getComputedStyle(document.body).backgroundColor"));
            Assert.Equal("rgb(24, 24, 27)",
                await page.EvaluateAsync<string>("() => getComputedStyle(document.querySelector('.zauber-account-card')).backgroundColor"));
            Assert.Equal("dark",
                await page.EvaluateAsync<string>("() => getComputedStyle(document.querySelector('.zauber-account')).colorScheme"));
            await AssertAxeCleanAsync(page, "/Account/Login (system dark, no cookie)");
        }

        // System dark WITH explicit light cookie -> light theme wins
        await using (var lightOverride = await site.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = site.BaseUrl,
            ViewportSize = new ViewportSize { Width = 1440, Height = 900 },
            ColorScheme = ColorScheme.Dark,
            ReducedMotion = ReducedMotion.Reduce
        }))
        {
            await lightOverride.AddCookiesAsync([AdminThemes.Cookie(site.BaseUrl, "standard")]);
            var page = await lightOverride.NewPageAsync();
            await page.GotoAsync("/Account/Login");
            await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("data-zauber-theme", "light");
            Assert.Equal("rgb(244, 245, 247)",
                await page.EvaluateAsync<string>("() => getComputedStyle(document.body).backgroundColor"));
            Assert.Equal("rgb(255, 255, 255)",
                await page.EvaluateAsync<string>("() => getComputedStyle(document.querySelector('.zauber-account-card')).backgroundColor"));
        }
    }

    [Fact]
    public async Task Locked_out_after_six_wrong_passwords()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var email = $"lockout-{suffix}@example.test";
        await site.Data.CreateUserAsync($"Lockout {suffix}", email, Constants.Roles.EditorRoleName,
            TestContext.Current.CancellationToken);

        await using var context = await site.NewContextAsync(1440, 900, signedIn: false);
        var page = await context.NewPageAsync();
        await page.GotoAsync("/Account/Login");

        for (var attempt = 1; attempt <= 6; attempt++)
        {
            await page.Locator("#email").FillAsync(email);
            await page.Locator("#password").FillAsync($"Wrong-Passw0rd-{attempt}!");
            var responseTask = page.WaitForResponseAsync(r =>
                r.Request.Method == "POST" && new Uri(r.Url).AbsolutePath.Equals("/Account/Login", StringComparison.OrdinalIgnoreCase));
            await page.Locator("button[type=submit]").ClickAsync();
            await responseTask;
            await Assertions.Expect(page.Locator("#login-alert")).ToBeVisibleAsync();
        }

        // After 6 wrong passwords: lockout alert only, email kept, password cleared, NO field marked aria-invalid (s11-f)
        var alert = page.Locator("#login-alert");
        await Assertions.Expect(alert).ToContainTextAsync("Too many failed sign-in attempts. Please wait a few minutes and try again.");
        await Assertions.Expect(page.Locator("#email")).ToHaveValueAsync(email);
        await Assertions.Expect(page.Locator("#password")).ToHaveValueAsync("");
        await Assertions.Expect(page.Locator("#email")).Not.ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(page.Locator("#password")).Not.ToHaveAttributeAsync("aria-invalid", "true");
    }

    [Fact]
    public async Task Refused_post_does_not_send_the_password_back()
    {
        const string sentinel = "Secret-Sentinel-P8b-98765!";
        const string confirmSentinel = "Confirm-Sentinel-P8b-54321!";
        await using var context = await site.NewContextAsync(1440, 900, signedIn: false);
        var page = await context.NewPageAsync();

        // 1. Login: wrong password refused by MembershipService
        await page.GotoAsync("/Account/Login");
        await page.Locator("#email").FillAsync(SampleSite.AdminEmail);
        await page.Locator("#password").FillAsync(sentinel);
        var loginResponseTask = page.WaitForResponseAsync(r =>
            r.Request.Method == "POST" && new Uri(r.Url).AbsolutePath.Equals("/Account/Login", StringComparison.OrdinalIgnoreCase));
        await page.Locator("button[type=submit]").ClickAsync();
        var loginHtml = await (await loginResponseTask).TextAsync();
        Assert.DoesNotContain(sentinel, loginHtml, StringComparison.Ordinal);
        await Assertions.Expect(page.Locator("#password")).ToHaveValueAsync("");

        // 2. Login: invalid email refused by DataAnnotations (OnInvalidSubmit)
        await page.Locator("#email").FillAsync("not-an-email");
        await page.Locator("#password").FillAsync(sentinel);
        var loginInvalidTask = page.WaitForResponseAsync(r =>
            r.Request.Method == "POST" && new Uri(r.Url).AbsolutePath.Equals("/Account/Login", StringComparison.OrdinalIgnoreCase));
        await page.Locator("button[type=submit]").ClickAsync();
        var loginInvalidHtml = await (await loginInvalidTask).TextAsync();
        Assert.DoesNotContain(sentinel, loginInvalidHtml, StringComparison.Ordinal);
        await Assertions.Expect(page.Locator("#password")).ToHaveValueAsync("");

        // 3. ResetPassword: mismatched confirm password (OnInvalidSubmit)
        await page.GotoAsync("/Account/ResetPassword?code=dGVzdC1jb2Rl&email=ada@example.test");
        await page.Locator("#password").FillAsync(sentinel);
        await page.Locator("#confirm-password").FillAsync(confirmSentinel);
        var resetResponseTask = page.WaitForResponseAsync(r =>
            r.Request.Method == "POST" && new Uri(r.Url).AbsolutePath.Equals("/Account/ResetPassword", StringComparison.OrdinalIgnoreCase));
        await page.Locator("button[type=submit]").ClickAsync();
        var resetHtml = await (await resetResponseTask).TextAsync();
        Assert.DoesNotContain(sentinel, resetHtml, StringComparison.Ordinal);
        Assert.DoesNotContain(confirmSentinel, resetHtml, StringComparison.Ordinal);
        await Assertions.Expect(page.Locator("#password")).ToHaveValueAsync("");
        await Assertions.Expect(page.Locator("#confirm-password")).ToHaveValueAsync("");

        // 3b. ZA-1484: ResetPassword OnValidSubmit invalid-token refusal clears both passwords
        await page.Locator("#password").FillAsync(sentinel);
        await page.Locator("#confirm-password").FillAsync(sentinel);
        var resetInvalidTokenTask = page.WaitForResponseAsync(r =>
            r.Request.Method == "POST" && new Uri(r.Url).AbsolutePath.Equals("/Account/ResetPassword", StringComparison.OrdinalIgnoreCase));
        await page.Locator("button[type=submit]").ClickAsync();
        var resetInvalidTokenHtml = await (await resetInvalidTokenTask).TextAsync();
        Assert.DoesNotContain(sentinel, resetInvalidTokenHtml, StringComparison.Ordinal);
        await Assertions.Expect(page.Locator("#password")).ToHaveValueAsync("");
        await Assertions.Expect(page.Locator("#confirm-password")).ToHaveValueAsync("");

        // 4. Register: OnInvalidSubmit (bad email), OnValidSubmit FormProtection (TooFast), and OnValidSubmit Identity password refusal
        await WithRegistrationOpenAsync(async () =>
        {
            await page.GotoAsync("/Account/Register");
            await page.Locator("#username").FillAsync("p8btester");
            await page.Locator("#email").FillAsync("bad-email");
            await page.Locator("#password").FillAsync(sentinel);
            var regResponseTask = page.WaitForResponseAsync(r =>
                r.Request.Method == "POST" && new Uri(r.Url).AbsolutePath.Equals("/Account/Register", StringComparison.OrdinalIgnoreCase));
            await page.Locator("button[type=submit]").ClickAsync();
            var regHtml = await (await regResponseTask).TextAsync();
            Assert.DoesNotContain(sentinel, regHtml, StringComparison.Ordinal);
            await Assertions.Expect(page.Locator("#password")).ToHaveValueAsync("");

            // 4b. ZA-1484: Register OnValidSubmit refused by FormProtection (TooFast)
            await page.Locator("#email").FillAsync("p8btester@example.test");
            await page.Locator("#password").FillAsync(sentinel);
            var regFastTask = page.WaitForResponseAsync(r =>
                r.Request.Method == "POST" && new Uri(r.Url).AbsolutePath.Equals("/Account/Register", StringComparison.OrdinalIgnoreCase));
            await page.Locator("button[type=submit]").ClickAsync();
            var regFastHtml = await (await regFastTask).TextAsync();
            Assert.DoesNotContain(sentinel, regFastHtml, StringComparison.Ordinal);
            await Assertions.Expect(page.Locator("#password")).ToHaveValueAsync("");

            // 4c. ZA-1484: Register OnValidSubmit refused by ASP.NET Identity password policy (passes DataAnnotations >= 8 chars,
            // fails digit/uppercase after the FormProtection minimum fill window passes on the preserved token)
            const string weakSentinel = "weakonlysentinelpw";
            await page.WaitForTimeoutAsync(3200);
            await page.Locator("#email").FillAsync("p8btester@example.test");
            await page.Locator("#password").FillAsync(weakSentinel);
            var regPolicyTask = page.WaitForResponseAsync(r =>
                r.Request.Method == "POST" && new Uri(r.Url).AbsolutePath.Equals("/Account/Register", StringComparison.OrdinalIgnoreCase));
            await page.Locator("button[type=submit]").ClickAsync();
            var regPolicyHtml = await (await regPolicyTask).TextAsync();
            await Assertions.Expect(page.Locator(".zauber-alert-error").First).ToBeVisibleAsync();
            Assert.DoesNotContain(weakSentinel, regPolicyHtml, StringComparison.Ordinal);
            await Assertions.Expect(page.Locator("#password")).ToHaveValueAsync("");
        });
    }

    [Fact]
    public async Task Account_and_fallback_pages_pass_axe_and_keyboard_checks()
    {
        // Check WCAG 2.2 AA (0 violations) across 1440 light, 1440 dark, and 390 light on account & fallback pages
        var configs = new[]
        {
            (Name: "1440-light", Width: 1440, Height: 900, Dark: false),
            (Name: "1440-dark", Width: 1440, Height: 900, Dark: true),
            (Name: "390-light", Width: 390, Height: 844, Dark: false)
        };

        var paths = new[]
        {
            "/Account/Login",
            "/Account/ForgotPassword",
            "/Account/ResetPassword",
            "/Account/ResetPassword?code=dGVzdC1jb2Rl&email=ada@example.test",
            "/Account/ConfirmEmail",
            "/this-page-does-not-exist-p8b"
        };

        foreach (var cfg in configs)
        {
            await using var context = await site.NewContextAsync(cfg.Width, cfg.Height, signedIn: false, dark: cfg.Dark);
            var page = await context.NewPageAsync();
            foreach (var path in paths)
            {
                await page.GotoAsync(path);
                await Assertions.Expect(page.Locator("h1.zauber-page-title")).ToBeVisibleAsync();
                await AssertAxeCleanAsync(page, $"{path} ({cfg.Name})");
                if (cfg.Width == 390)
                {
                    var overflow = await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > window.innerWidth");
                    Assert.False(overflow, $"Horizontal overflow at 390px on {path}");
                }
            }

            // Registration on (j03-a) and AccessDenied (j04-a)
            await WithRegistrationOpenAsync(async () =>
            {
                await page.GotoAsync("/Account/Register");
                await Assertions.Expect(page.Locator("h1.zauber-page-title")).ToHaveTextAsync("Create an account");
                await AssertAxeCleanAsync(page, $"/Account/Register ({cfg.Name})");
            });

            await using var signedInCtx = await site.NewContextAsync(cfg.Width, cfg.Height, signedIn: true, dark: cfg.Dark);
            var signedInPage = await signedInCtx.NewPageAsync();
            await signedInPage.GotoAsync("/Account/AccessDenied");
            await Assertions.Expect(signedInPage.Locator("h1.zauber-page-title")).ToHaveTextAsync("Access denied");
            await AssertAxeCleanAsync(signedInPage, $"/Account/AccessDenied ({cfg.Name})");
        }

        // Keyboard journey on /Account/Login: Tab reaches Email, Password, Show password toggle (Space toggles!), Remember me, Log in, Forgot your password?
        await using var kbContext = await site.NewContextAsync(1440, 900, signedIn: false);
        var kbPage = await kbContext.NewPageAsync();
        await kbPage.GotoAsync("/Account/Login");
        await kbPage.Locator("#email").FocusAsync();
        await Assertions.Expect(kbPage.Locator("#email")).ToBeFocusedAsync();

        await kbPage.Keyboard.PressAsync("Tab");
        await Assertions.Expect(kbPage.Locator("#password")).ToBeFocusedAsync();

        await kbPage.Keyboard.PressAsync("Tab");
        var toggle = kbPage.Locator(".zauber-account-pw button[aria-controls=\"password\"]");
        await Assertions.Expect(toggle).ToBeFocusedAsync();
        await kbPage.Keyboard.PressAsync("Space");
        await Assertions.Expect(kbPage.Locator("#password")).ToHaveAttributeAsync("type", "text");
        await kbPage.Keyboard.PressAsync("Space");
        await Assertions.Expect(kbPage.Locator("#password")).ToHaveAttributeAsync("type", "password");

        await kbPage.Keyboard.PressAsync("Tab");
        await Assertions.Expect(kbPage.Locator("input[type=checkbox]")).ToBeFocusedAsync();

        await kbPage.Keyboard.PressAsync("Tab");
        await Assertions.Expect(kbPage.Locator("button[type=submit]")).ToBeFocusedAsync();

        await kbPage.Keyboard.PressAsync("Tab");
        await Assertions.Expect(kbPage.GetByRole(AriaRole.Link, new() { Name = "Forgot your password?" })).ToBeFocusedAsync();

        // NotFound404 (j08-a): registration off stays the site's 404
        var offResponse = await kbContext.APIRequest.GetAsync("/Account/Register");
        Assert.Equal(404, offResponse.Status);
        await kbPage.GotoAsync("/Account/Register");
        await Assertions.Expect(kbPage.Locator("h1.zauber-page-title")).ToHaveTextAsync("We can't find that page");
        await Assertions.Expect(kbPage.GetByRole(AriaRole.Link, new() { Name = "Go to the home page" })).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Account_redirects_succeed_with_BlazorDisableThrowNavigationException_enabled()
    {
        // Guard: this E2E host must actually run with the .NET 10/11 BlazorDisableThrowNavigationException switch enabled
        Assert.True(
            AppContext.TryGetSwitch("Microsoft.AspNetCore.Components.Endpoints.NavigationManager.DisableThrowNavigationException", out var disabled) && disabled,
            "ZauberCMS.Admin.E2E must run with BlazorDisableThrowNavigationException=true.");

        await using var context = await site.NewContextAsync(1440, 900, signedIn: false);
        var page = await context.NewPageAsync();

        // 1. ExternalLogin with RemoteError redirects to /Account/Login with the remote error status (not 500)
        var remoteErrorResponse = await page.GotoAsync("/Account/ExternalLogin?RemoteError=access_denied");
        Assert.NotNull(remoteErrorResponse);
        Assert.Equal(200, remoteErrorResponse.Status);
        await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath.Equals("/Account/Login", StringComparison.OrdinalIgnoreCase));
        await Assertions.Expect(page.Locator("#login-alert")).ToContainTextAsync("access_denied");

        // 2. ExternalLogin without external login info redirects to /Account/Login cleanly (not 500)
        var missingInfoResponse = await page.GotoAsync("/Account/ExternalLogin?Action=LoginCallback");
        Assert.NotNull(missingInfoResponse);
        Assert.Equal(200, missingInfoResponse.Status);
        await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath.Equals("/Account/Login", StringComparison.OrdinalIgnoreCase));
        await Assertions.Expect(page.Locator("#login-alert")).ToBeVisibleAsync();

        // 3. /Account/Login POST sign-in redirects cleanly to /admin/content (not 500)
        await page.Locator("#email").FillAsync(SampleSite.AdminEmail);
        await page.Locator("#password").FillAsync(SampleSite.Password);
        await page.Locator("button[type=submit]").ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath.StartsWith("/admin", StringComparison.Ordinal));
        await AdminPage.WaitForShellAsync(page);
    }

    private static async Task AssertAxeCleanAsync(IPage page, string label)
    {
        var violations = await AxeReport.RunAsync(page);
        Assert.True(violations.Count == 0,
            $"axe violations on {label}:\n" +
            string.Join("\n", violations.Select(v => $"  [{v.Impact}] {v.Rule}: {v.Help} ({string.Join(", ", v.Nodes.Select(n => n.Target))})")));
    }

    private async Task WithRegistrationOpenAsync(Func<Task> action)
    {
        await SetAllowRegistrationAsync(true);
        try
        {
            await action();
        }
        finally
        {
            await SetAllowRegistrationAsync(false);
        }
    }

    private Task SetAllowRegistrationAsync(bool allow) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var data = sp.GetRequiredService<IDataService>();
            var settings = await data.GetGlobalSettings();
            settings.AllowRegistration = allow;
            var result = await data.SaveGlobalDataAsync(new SaveGlobalDataParameters
            {
                Alias = Constants.GlobalSettings,
                Data = JsonSerializer.Serialize(settings)
            }, TestContext.Current.CancellationToken);
            Assert.True(result.Success);
            return true;
        });
}
