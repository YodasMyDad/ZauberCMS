using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Data.Parameters;
using ZauberCMS.Core.Extensions;
using Constants = ZauberCMS.Core.Constants;

namespace ZauberCMS.Admin.E2E;

/// <summary>
/// Captures after-shots of lane p8b's screens (R8.4: J01–J04, J08) at 1440×900 light/dark and 390×844 light.
/// Gated: runs only when <c>ZAUBER_P8B_SHOTS</c> is set to the output folder.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class AccountShots(AdminSite site)
{
    private static readonly string? Folder = Environment.GetEnvironmentVariable("ZAUBER_P8B_SHOTS");

    [Fact]
    public async Task Take_the_after_shots()
    {
        Assert.SkipWhen(string.IsNullOrWhiteSpace(Folder), "Set ZAUBER_P8B_SHOTS to a folder to take lane p8b's shots.");
        Directory.CreateDirectory(Folder!);

        var suffix = Guid.NewGuid().ToString("N")[..6];
        var resetEmail = $"shots-reset-{suffix}@example.test";
        var lockEmail = $"shots-lock-{suffix}@example.test";
        await site.Data.CreateUserAsync($"Shots Reset {suffix}", resetEmail, Constants.Roles.EditorRoleName, TestContext.Current.CancellationToken);
        await site.Data.CreateUserAsync($"Shots Lock {suffix}", lockEmail, Constants.Roles.EditorRoleName, TestContext.Current.CancellationToken);

        // s11-d (plain sign-in, no registration), s11-e (password shown), s11-g (390 password shown)
        await ShootAllModesAsync("s11-d-sign-in-plain", signedIn: false, async page =>
        {
            await page.GotoAsync("/Account/Login");
            await page.Locator("#email").FillAsync("ada@example.test");
            await page.Locator("#password").FillAsync("Sample-Passw0rd");
            await page.Locator(".zauber-account-pw button").FocusAsync();
        });

        await ShootAllModesAsync("s11-e-sign-in-password-shown", signedIn: false, async page =>
        {
            await page.GotoAsync("/Account/Login");
            await page.Locator("#email").FillAsync("ada@example.test");
            await page.Locator("#password").FillAsync("Sample-Passw0rd");
            await page.Locator(".zauber-account-pw button").ClickAsync();
        });

        // s11-c (sign-in error)
        await ShootAllModesAsync("s11-c-sign-in-error", signedIn: false, async page =>
        {
            await page.GotoAsync("/Account/Login");
            await page.Locator("#email").FillAsync(resetEmail);
            await page.Locator("#password").FillAsync("Wrong-Passw0rd!");
            await page.Locator("button[type=submit]").ClickAsync();
            await Assertions.Expect(page.Locator("#login-alert")).ToBeVisibleAsync();
        });

        // s11-f (locked out)
        await ShootAllModesAsync("s11-f-sign-in-locked-out", signedIn: false, async page =>
        {
            await page.GotoAsync("/Account/Login");
            for (var i = 0; i < 6; i++)
            {
                await page.Locator("#email").FillAsync(lockEmail);
                await page.Locator("#password").FillAsync($"Wrong-{i}-Passw0rd!");
                var responseTask = page.WaitForResponseAsync(r =>
                    r.Request.Method == "POST" && new Uri(r.Url).AbsolutePath.Equals("/Account/Login", StringComparison.OrdinalIgnoreCase));
                await page.Locator("button[type=submit]").ClickAsync();
                await responseTask;
                await Assertions.Expect(page.Locator("#login-alert")).ToBeVisibleAsync();
                if ((await page.Locator("#login-alert").InnerTextAsync()).Contains("Too many"))
                {
                    break;
                }
            }
        });

        // s11-h (already signed in)
        await ShootAllModesAsync("s11-h-sign-in-already-signed-in", signedIn: true, async page =>
        {
            await page.GotoAsync("/Account/Login");
            await Assertions.Expect(page.Locator(".zauber-alert-warning")).ToBeVisibleAsync();
        });

        // j02-a (forgot password), j02-b (forgot password sent)
        await ShootAllModesAsync("j02-a-forgot-password", signedIn: false, async page =>
        {
            await page.GotoAsync("/Account/ForgotPassword");
            await Assertions.Expect(page.Locator("#email")).ToBeVisibleAsync();
        });

        string? resetUrl = null;
        await ShootAllModesAsync("j02-b-forgot-password-sent", signedIn: false, async page =>
        {
            await page.GotoAsync("/Account/ForgotPassword");
            await page.Locator("#email").FillAsync(resetEmail);
            await page.GetByRole(AriaRole.Button, new() { Name = "Send reset link" }).ClickAsync();
            await Assertions.Expect(page.Locator(".zauber-alert-success")).ToBeVisibleAsync();
            var sent = FakeEmailProvider.Sent.LastOrDefault(m => string.Equals(m.To, resetEmail, StringComparison.OrdinalIgnoreCase));
            if (sent != null)
            {
                var m = Regex.Match(sent.Body, @"href=['""](?<url>[^'""]+/Account/ResetPassword[^'""]+)['""]", RegexOptions.IgnoreCase);
                if (m.Success) resetUrl = System.Net.WebUtility.HtmlDecode(m.Groups["url"].Value);
            }
        });

        // j02-c (reset password), j02-d (reset refused), j02-f (invalid link)
        await ShootAllModesAsync("j02-c-reset-password", signedIn: false, async page =>
        {
            await page.GotoAsync(resetUrl!);
            await Assertions.Expect(page.Locator("#password")).ToBeVisibleAsync();
        });

        await ShootAllModesAsync("j02-d-reset-password-refused", signedIn: false, async page =>
        {
            await page.GotoAsync(resetUrl!);
            await page.Locator("#password").FillAsync("New-Passw0rd-1!");
            await page.Locator("#confirm-password").FillAsync("Mismatch-Passw0rd-2!");
            await page.GetByRole(AriaRole.Button, new() { Name = "Reset password" }).ClickAsync();
            await Assertions.Expect(page.Locator("#confirm-password-error")).ToBeVisibleAsync();
        });

        await ShootAllModesAsync("j02-f-reset-link-not-valid", signedIn: false, async page =>
        {
            await page.GotoAsync("/Account/ResetPassword?code=not-valid!!!");
            await Assertions.Expect(page.Locator(".zauber-alert-error")).ToBeVisibleAsync();
        });

        // j02-e (reset done — run once per mode with fresh tokens or shoot light/dark/mobile via fresh users)
        await ShootPerModeAsync("j02-e-reset-password-done", signedIn: false, async (page, tag) =>
        {
            var e = $"shots-done-{suffix}-{tag}@example.test";
            await site.Data.CreateUserAsync($"Shots Done {tag}", e, Constants.Roles.EditorRoleName, TestContext.Current.CancellationToken);
            await page.GotoAsync("/Account/ForgotPassword");
            await page.Locator("#email").FillAsync(e);
            await page.GetByRole(AriaRole.Button, new() { Name = "Send reset link" }).ClickAsync();
            await Assertions.Expect(page.Locator(".zauber-alert-success")).ToBeVisibleAsync();
            var sent = FakeEmailProvider.Sent.Last(m => string.Equals(m.To, e, StringComparison.OrdinalIgnoreCase));
            var url = System.Net.WebUtility.HtmlDecode(
                Regex.Match(sent.Body, @"href=['""](?<url>[^'""]+/Account/ResetPassword[^'""]+)['""]", RegexOptions.IgnoreCase).Groups["url"].Value);
            await page.GotoAsync(url);
            await page.Locator("#password").FillAsync("Done-Passw0rd-9!");
            await page.Locator("#confirm-password").FillAsync("Done-Passw0rd-9!");
            await page.GetByRole(AriaRole.Button, new() { Name = "Reset password" }).ClickAsync();
            await Assertions.Expect(page.Locator(".zauber-alert-success")).ToBeVisibleAsync();
        });

        // s11-b (sign-in with Register on), j03-a (register), j03-b (register refused)
        await SetAllowRegistrationAsync(true);
        try
        {
            await ShootAllModesAsync("s11-b-sign-in", signedIn: false, async page =>
            {
                await page.GotoAsync("/Account/Login");
                await Assertions.Expect(page.GetByRole(AriaRole.Link, new() { Name = "Register as a new user" })).ToBeVisibleAsync();
            });

            await ShootAllModesAsync("j03-a-register", signedIn: false, async page =>
            {
                await page.GotoAsync("/Account/Register");
                await Assertions.Expect(page.Locator("#username")).ToBeVisibleAsync();
            });

            await ShootAllModesAsync("j03-b-register-refused", signedIn: false, async page =>
            {
                await page.GotoAsync("/Account/Register");
                await page.Locator("#username").FillAsync("amara");
                await page.Locator("#email").FillAsync("not-an-email");
                await page.Locator("#password").FillAsync("short");
                await page.GetByRole(AriaRole.Button, new() { Name = "Register" }).ClickAsync();
                await Assertions.Expect(page.Locator("#email-error")).ToBeVisibleAsync();
            });
        }
        finally
        {
            await SetAllowRegistrationAsync(false);
        }

        // j03-e (confirm email failed)
        await ShootAllModesAsync("j03-e-confirm-email-failed", signedIn: false, async page =>
        {
            await page.GotoAsync("/Account/ConfirmEmail");
            await Assertions.Expect(page.Locator(".zauber-alert-error")).ToBeVisibleAsync();
        });

        // j04-a (access denied)
        await ShootAllModesAsync("j04-a-access-denied", signedIn: true, async page =>
        {
            await page.GotoAsync("/Account/AccessDenied");
            await Assertions.Expect(page.Locator("h1.zauber-page-title")).ToHaveTextAsync("Access denied");
        });

        // j08-a (not found 404)
        await ShootAllModesAsync("j08-a-not-found", signedIn: false, async page =>
        {
            await page.GotoAsync("/this-page-does-not-exist-p8b-shots");
            await Assertions.Expect(page.Locator("h1.zauber-page-title")).ToHaveTextAsync("We can't find that page");
        });
    }

    private Task ShootAllModesAsync(string name, bool signedIn, Func<IPage, Task> prepare) =>
        ShootPerModeAsync(name, signedIn, (page, _) => prepare(page));

    private async Task ShootPerModeAsync(string name, bool signedIn, Func<IPage, string, Task> prepare)
    {
        var modes = new[]
        {
            (Tag: "light", Width: 1440, Height: 900, Dark: false),
            (Tag: "dark", Width: 1440, Height: 900, Dark: true),
            (Tag: "390-light", Width: 390, Height: 844, Dark: false)
        };
        foreach (var m in modes)
        {
            await using var ctx = await site.NewContextAsync(m.Width, m.Height, signedIn: signedIn, dark: m.Dark);
            var page = await ctx.NewPageAsync();
            await prepare(page, m.Tag);
            await page.EvaluateAsync("() => document.fonts.ready.then(() => new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r))))");
            await page.ScreenshotAsync(new PageScreenshotOptions
            {
                Path = Path.Combine(Folder!, $"{name}-{m.Tag}.png"),
                FullPage = true
            });
        }
    }

    private Task SetAllowRegistrationAsync(bool allow) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var data = sp.GetRequiredService<IDataService>();
            var settings = await data.GetGlobalSettings();
            settings.AllowRegistration = allow;
            await data.SaveGlobalDataAsync(new SaveGlobalDataParameters
            {
                Alias = Constants.GlobalSettings,
                Data = JsonSerializer.Serialize(settings)
            }, TestContext.Current.CancellationToken);
            return true;
        });
}
