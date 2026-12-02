using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Core.Content;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Parameters;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// The preview of a page's saved draft (UI redesign R3.12, SB1; mock-ups workspace/c17-b, c17-c, c17-d):
/// <c>/admin/content/preview/{id}</c> shows the draft in a frame, as the site renders it, under ZauberCMS's bar
/// ("Preview mode", Exit preview); the live page stays the published one. Signed out, the sign-in page comes back to
/// the preview; without Content, access is denied. Exit preview closes the tab. Each test opens the preview's address
/// itself (the Save and preview button comes with the workspace's footer): in a tab opened by name, as the button opens
/// it, or straight in the address bar. A test that saves a draft does it on a page of its own under Legal, so it runs
/// with the tree tests that add pages (TreeDataChangesCollection).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class PreviewTests(AdminSite site)
{
    private const string Bar = ".zauber-preview-bar";
    private const string Exit = "button.zauber-preview-exit";
    private const string Frame = "iframe.zauber-preview-frame";

    [Fact]
    public async Task Preview_shows_saved_draft_not_published()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var published = $"Published name {suffix}";
        var drafted = $"Draft name {suffix}";
        var created = await site.Data.CreatePageAsync(published, site.Data.LegalId);
        try
        {
            await SaveDraftAsync(created.Id, drafted);
            var logMark = SiteLog.Instance.Mark();

            await using var context = await site.NewContextAsync(1280, 800);
            var admin = await context.NewPageAsync();
            await AdminPage.GotoAsync(admin, "/admin/content");
            var preview = await OpenPreviewTabAsync(admin, created.Id);

            // The frame shows the saved draft, by the page's own view and layout: waited for first, so what follows
            // reads the tab as drawn with its page in it (ZA-917)
            var page = preview.FrameLocator(Frame);
            await Assertions.Expect(page.Locator("body")).ToContainTextAsync(drafted);
            await Assertions.Expect(page.Locator("body")).Not.ToContainTextAsync(published);
            await Assertions.Expect(preview.Locator("meta[name=robots]")).ToHaveAttributeAsync("content", "noindex, nofollow");

            // The bar: "Preview mode" (no page name) and Exit preview, in a labelled region
            var bar = preview.Locator(Bar);
            await Assertions.Expect(bar).ToHaveAttributeAsync("role", "region");
            await Assertions.Expect(bar.Locator(".zauber-preview-mode")).ToHaveTextAsync("Preview mode");
            await Assertions.Expect(bar).Not.ToContainTextAsync(drafted);
            await Assertions.Expect(preview.Locator(Exit)).ToHaveAccessibleNameAsync("Exit preview");
            await Assertions.Expect(preview).ToHaveTitleAsync(drafted);
            await Assertions.Expect(preview.Locator(Frame)).ToHaveAttributeAsync("title", "Page preview");
            // The bar sits at the bottom, 40px high, under the page's frame: measured once the browser has them there,
            // never in a layout still settling (ZA-917), then read for the message a wrong size gives
            await Assertions.Expect(bar).ToHaveCSSAsync("height", "40px");
            await Assertions.Expect(preview.Locator(Exit)).ToHaveCSSAsync("height", "40px");
            await preview.WaitForFunctionAsync(
                """
                ([bar, frame]) => {
                    const b = document.querySelector(bar)?.getBoundingClientRect();
                    const f = document.querySelector(frame)?.getBoundingClientRect();
                    return !!b && !!f && Math.abs(b.bottom - window.innerHeight) < 0.5 && Math.abs(f.bottom - b.top) < 0.5;
                }
                """, new[] { Bar, Frame });
            var barBox = (await bar.BoundingBoxAsync())!;
            var frameBox = (await preview.Locator(Frame).BoundingBoxAsync())!;
            Assert.Equal(40, barBox.Height, 0.5);
            Assert.Equal(800, barBox.Y + barBox.Height, 0.5);
            Assert.Equal(barBox.Y, frameBox.Y + frameBox.Height, 0.5);
            var axe = await AxeReport.RunAsync(bar);
            Assert.True(axe.Count == 0, "axe: " + string.Join("; ", axe.Select(v => v.Rule + " " + v.Help)));

            // Never stored, never indexed; the tab is never framed, the page in it only by this site
            var tab = await context.APIRequest.GetAsync(ContentPreview.Url(created.Id));
            var frame = await context.APIRequest.GetAsync(ContentPreview.PageUrl(created.Id));
            foreach (var response in new[] { tab, frame })
            {
                Assert.Equal(200, response.Status);
                Assert.Contains("no-store", response.Headers["cache-control"], StringComparison.Ordinal);
                Assert.Equal("noindex, nofollow", response.Headers["x-robots-tag"]);
            }

            Assert.Equal("DENY", tab.Headers["x-frame-options"]);
            Assert.Contains("frame-ancestors 'none'", tab.Headers["content-security-policy"], StringComparison.Ordinal);
            Assert.Equal("SAMEORIGIN", frame.Headers["x-frame-options"]);
            Assert.Equal("frame-ancestors 'self'", frame.Headers["content-security-policy"]);

            // The live page is the published one, for a visitor and for the signed-in editor alike
            var url = await LiveUrlAsync(created.Id);
            await using var visitorContext = await site.NewContextAsync(1280, 800, signedIn: false);
            foreach (var visitor in new[] { await visitorContext.NewPageAsync(), await context.NewPageAsync() })
            {
                await visitor.GotoAsync(url);
                await Assertions.Expect(visitor.Locator("body")).ToContainTextAsync(published);
                await Assertions.Expect(visitor.Locator("body")).Not.ToContainTextAsync(drafted);
                await Assertions.Expect(visitor.Locator(Bar)).ToHaveCountAsync(0);
            }

            var logged = SiteLog.Instance.ErrorsSince(logMark);
            Assert.True(logged.Count == 0, "Errors logged while previewing:\n" + string.Join("\n", logged));
        }
        finally
        {
            await site.Data.DeletePageAsync(created.Id);
        }
    }

    // R3.12 (c17-a, c17-e; RV-30, RV-156): the footer's Save and preview saves the draft, then shows it in the page's
    // named tab, opened on the click; again, by Ctrl Shift P, the same tab; refused, the empty tab it opened goes
    [Fact]
    public async Task Save_and_preview_saves_then_opens_the_tab()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var published = $"Preview button {suffix}";
        var created = await site.Data.CreatePageAsync(published, site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var admin = await context.NewPageAsync();
            await AdminPage.GotoAsync(admin, $"/admin/content/updatecontent/{created.Id}");
            var nameBox = admin.Locator(".zauber-ws-head input.zauber-name-input");
            await nameBox.WaitForAsync();
            await AdminPage.WaitForLoadedAsync(admin);

            // The footer's first action, tertiary, before Save; its tooltip and keys (c17-a)
            var button = admin.Locator(".zauber-ws > .zauber-footer-actions [data-zauber-preview]");
            await Assertions.Expect(button).ToHaveAccessibleNameAsync("Save and preview");
            await Assertions.Expect(button).ToHaveAttributeAsync("aria-keyshortcuts", "Control+Shift+P");
            await Assertions.Expect(button).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("rz-variant-text"));
            var buttons = admin.Locator(".zauber-ws > .zauber-footer-actions .rz-button:visible");
            await Assertions.Expect(buttons.First).ToHaveAccessibleNameAsync("Save and preview");
            await Assertions.Expect(buttons.Nth(1)).ToHaveAccessibleNameAsync("Save");
            await button.HoverAsync();
            var tip = admin.Locator(".zauber-preview-tip");
            await Assertions.Expect(tip).ToBeVisibleAsync();
            await Assertions.Expect(tip).ToContainTextAsync("Save, then open the draft in a new tab");
            await Assertions.Expect(tip.Locator(".zauber-kbd")).ToHaveTextAsync("Ctrl Shift P");
            await Assertions.Expect(button).ToHaveAccessibleDescriptionAsync(
                new System.Text.RegularExpressions.Regex("^Save, then open the draft in a new tab"));
            await admin.Keyboard.PressAsync("Escape");
            await Assertions.Expect(tip).ToBeHiddenAsync();

            // Saved as a draft over the published page, then shown in the page's own tab
            var drafted = $"Drafted {suffix}";
            await nameBox.FillAsync(drafted);
            var preview = await admin.RunAndWaitForPopupAsync(() => button.ClickAsync());
            await AdminPage.WaitForUrlAsync(preview, url => new Uri(url).AbsolutePath == ContentPreview.Url(created.Id));
            Assert.Equal(ContentPreview.WindowName(created.Id), await preview.EvaluateAsync<string>("() => window.name"));
            await Assertions.Expect(preview.FrameLocator(Frame).Locator("body")).ToContainTextAsync(drafted);
            await Assertions.Expect(button).ToHaveAccessibleNameAsync("Saved");
            var stored = await site.Data.GetPageAsync(created.Id);
            Assert.Equal(published, stored!.Name);
            Assert.Equal(drafted, stored.UnpublishedContent!.JsonContent.Name);

            // Ctrl Shift P, typed in the name box: what is typed is saved, and the same tab shows it again
            var again = $"Drafted again {suffix}";
            await admin.BringToFrontAsync();
            await nameBox.FillAsync(again);
            await admin.Keyboard.PressAsync("Control+Shift+P");
            await Assertions.Expect(preview.FrameLocator(Frame).Locator("body")).ToContainTextAsync(again,
                new() { Timeout = 15000 });
            Assert.Equal(again, (await site.Data.GetPageAsync(created.Id))!.UnpublishedContent!.JsonContent.Name);
            Assert.Equal(2, context.Pages.Count);

            // Refused (no name), with the preview's tab gone: the empty tab the click opened is closed again
            await preview.CloseAsync();
            await nameBox.FillAsync(string.Empty);
            var blank = await admin.RunAndWaitForPopupAsync(() => button.ClickAsync());
            var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            blank.Close += (_, _) => closed.TrySetResult();
            if (!blank.IsClosed)
            {
                await closed.Task.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
            }

            await Assertions.Expect(admin.Locator(".zauber-ws .zauber-form-errors-fields"))
                .ToHaveTextAsync("Fix 1 problem before this page can be saved");
            Assert.Equal(again, (await site.Data.GetPageAsync(created.Id))!.UnpublishedContent!.JsonContent.Name);
            await AdminPage.AssertNoErrorAsync(admin);
        }
        finally
        {
            await site.Data.DeletePageAsync(created.Id);
        }
    }

    // ZA-968: Ctrl Shift P typed in a property's field saves, and the save draws the fields again; the focus goes to the
    // field in the same place, as Ctrl S's does (ZA-821), not to the page
    [Fact]
    public async Task ZA968_Ctrl_Shift_P_keeps_the_focus_in_the_field_it_was_pressed_in()
    {
        var created = await site.Data.CreatePageAsync($"Preview keys {Guid.NewGuid().ToString("N")[..6]}", site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var admin = await context.NewPageAsync();
            await AdminPage.GotoAsync(admin, $"/admin/content/updatecontent/{created.Id}");
            await AdminPage.WaitForLoadedAsync(admin);
            var heading = admin.Locator(".zauber-ws-scroll [role=tabpanel]:visible input.rz-textbox").First;
            var button = admin.Locator(".zauber-ws > .zauber-footer-actions [data-zauber-preview]");

            await heading.FillAsync("Previewed by the keys");
            await Assertions.Expect(heading).ToBeFocusedAsync();
            var preview = await admin.RunAndWaitForPopupAsync(() => admin.Keyboard.PressAsync("Control+Shift+P"));
            await AdminPage.WaitForUrlAsync(preview, url => new Uri(url).AbsolutePath == ContentPreview.Url(created.Id));
            await Assertions.Expect(button).ToHaveAccessibleNameAsync("Saved");
            var stored = await site.Data.GetPageAsync(created.Id);
            Assert.Equal("Previewed by the keys", stored!.UnpublishedContent!.JsonContent.PropertyData
                .First(p => p.Alias == "heading").Value);
            await Assertions.Expect(heading).ToBeFocusedAsync();
            await Assertions.Expect(heading).ToHaveValueAsync("Previewed by the keys");
            await AdminPage.AssertNoErrorAsync(admin);
        }
        finally
        {
            await site.Data.DeletePageAsync(created.Id);
        }
    }

    // c17-e: at 390 Save and preview is its icon, a 44px target named by its words
    [Fact]
    public async Task Save_and_preview_is_an_icon_at_390()
    {
        await using var context = await site.NewContextAsync(390, 844);
        var admin = await context.NewPageAsync();
        await AdminPage.GotoAsync(admin, $"/admin/content/updatecontent/{site.Data.AboutId}");
        await admin.Locator(".zauber-ws-head input.zauber-name-input").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(admin);

        var button = admin.Locator(".zauber-ws > .zauber-footer-actions [data-zauber-preview]");
        await Assertions.Expect(button).ToHaveAccessibleNameAsync("Save and preview");
        var box = (await button.BoundingBoxAsync())!;
        Assert.True(box.Width >= 44 && box.Width < 60, $"An icon button, {box.Width}px wide");
        Assert.True(box.Height >= 44, $"A 44px target, {box.Height}px high");
        var axe = await AxeReport.RunAsync(admin.Locator(".zauber-ws > .zauber-footer-actions"));
        Assert.True(axe.Count == 0, "axe: " + string.Join("; ", axe.Select(v => v.Rule + " " + v.Help)));
    }

    [Fact]
    public async Task Signed_out_preview_signs_in_then_returns()
    {
        await using var context = await site.NewContextAsync(1280, 800, signedIn: false);
        var page = await context.NewPageAsync();
        var address = ContentPreview.Url(site.Data.AboutId);

        await page.GotoAsync(address);

        // The sign-in page, with the preview as the address to come back to (c17-d)
        await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath.Equals("/Account/Login", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(address, ReturnUrl(page.Url));
        await page.Locator("#email").FillAsync(SampleSite.AdminEmail);
        await page.Locator("#password").FillAsync(SampleSite.Password);
        await page.Locator("button[type=submit]").ClickAsync();

        await AdminPage.WaitForUrlAsync(page, url => new Uri(url).AbsolutePath == address);
        await Assertions.Expect(page.Locator(Bar)).ToBeVisibleAsync();
        await Assertions.Expect(page.FrameLocator(Frame).Locator("body")).ToContainTextAsync("About");
    }

    [Fact]
    public async Task Exit_preview_closes_the_tab()
    {
        await using var context = await site.NewContextAsync(1280, 800);
        var admin = await context.NewPageAsync();
        await AdminPage.GotoAsync(admin, "/admin/content");
        var preview = await OpenPreviewTabAsync(admin, site.Data.AboutId);
        await Assertions.Expect(preview.Locator(Bar)).ToBeVisibleAsync();

        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        preview.Close += (_, _) => closed.TrySetResult();

        // From the keyboard, as from the mouse: Exit preview is a button
        await preview.Locator(Exit).FocusAsync();
        try
        {
            await preview.Keyboard.PressAsync("Enter");
        }
        catch (PlaywrightException) when (preview.IsClosed)
        {
            // The tab closed while the key was still being pressed: what the test waits for
        }

        await closed.Task.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
        Assert.True(preview.IsClosed);
        Assert.False(admin.IsClosed);
    }

    [Fact]
    public async Task Exit_preview_in_a_tab_the_browser_keeps_open_goes_to_the_page_s_editor()
    {
        // A tab with somewhere to go back to, which no script opened: the browser refuses to close it. In the dark
        // theme, at 390px, where the bar is a 44px target (guide §10)
        await using var context = await site.NewContextAsync(390, 844, dark: true);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await page.GotoAsync(ContentPreview.Url(site.Data.AboutId));
        await Assertions.Expect(page.Locator(Bar)).ToBeVisibleAsync();
        Assert.Equal(44, (await page.Locator(Exit).BoundingBoxAsync())!.Height, 0.5);
        var axe = await AxeReport.RunAsync(page.Locator(Bar));
        Assert.True(axe.Count == 0, "axe: " + string.Join("; ", axe.Select(v => v.Rule + " " + v.Help)));

        await page.Locator(Exit).ClickAsync();

        await AdminPage.WaitForUrlAsync(page, url =>
            new Uri(url).AbsolutePath == $"/admin/content/updatecontent/{site.Data.AboutId:D}");
        Assert.False(page.IsClosed);
    }

    [Fact]
    public async Task Preview_is_for_users_who_may_open_Content_and_access_denied_for_others()
    {
        var address = ContentPreview.Url(site.Data.AboutId);

        // A member opens no section: access denied, with the preview as the refused address (c17-c)
        await using (var memberContext = await site.NewContextAsync(1280, 800, signedIn: false))
        {
            var member = await SignInToAsync(memberContext, "max@example.test", address);
            await AdminPage.WaitForUrlAsync(member, url =>
                new Uri(url).AbsolutePath.Equals("/Account/AccessDenied", StringComparison.OrdinalIgnoreCase));
            Assert.Equal(address, ReturnUrl(member.Url));
            await Assertions.Expect(member.Locator("h1")).ToHaveTextAsync("Access denied");
            await Assertions.Expect(member.Locator(Bar)).ToHaveCountAsync(0);

            // Nor the frame's address on its own
            var frame = await memberContext.APIRequest.GetAsync(ContentPreview.PageUrl(site.Data.AboutId),
                new APIRequestContextOptions { MaxRedirects = 0 });
            Assert.Equal(302, frame.Status);
            Assert.StartsWith("/Account/AccessDenied", new Uri(new Uri(site.BaseUrl), frame.Headers["location"]).AbsolutePath,
                StringComparison.OrdinalIgnoreCase);
        }

        // An editor, whose role opens Content (D66), previews
        await using var editorContext = await site.NewContextAsync(1280, 800, signedIn: false);
        var editor = await SignInToAsync(editorContext, "erin@example.test", address);
        await AdminPage.WaitForUrlAsync(editor, url => new Uri(url).AbsolutePath == address);
        await Assertions.Expect(editor.Locator(Bar)).ToBeVisibleAsync();
        await Assertions.Expect(editor.FrameLocator(Frame).Locator("body")).ToContainTextAsync("About");
    }

    // ---- helpers ----

    /// <summary>
    /// Opens the preview as Save and preview does: a tab by the page's name (<see cref="ContentPreview.WindowName"/>)
    /// from the admin's tab, then waits until the preview has drawn its frame's page.
    /// </summary>
    private static async Task<IPage> OpenPreviewTabAsync(IPage admin, Guid contentId)
    {
        var preview = await admin.RunAndWaitForPopupAsync(() => admin.EvaluateAsync(
            "([url, name]) => { window.open(url, name); }",
            new[] { ContentPreview.Url(contentId), ContentPreview.WindowName(contentId) }));
        await preview.WaitForLoadStateAsync(LoadState.Load);
        return preview;
    }

    /// <summary>Signs in on the sign-in page with <paramref name="returnUrl"/> as the address to come back to.</summary>
    private static async Task<IPage> SignInToAsync(IBrowserContext context, string email, string returnUrl)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync("/Account/Login?ReturnUrl=" + Uri.EscapeDataString(returnUrl));
        await page.Locator("#email").FillAsync(email);
        await page.Locator("#password").FillAsync(SampleSite.Password);
        await page.Locator("button[type=submit]").ClickAsync();
        return page;
    }

    private static string? ReturnUrl(string url)
    {
        var query = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(new Uri(url).Query);
        return query.TryGetValue("ReturnUrl", out var value) ? value.ToString() : null;
    }

    /// <summary>A "Save only" of the page with a new name, as the editor's Save does on a published page.</summary>
    private Task SaveDraftAsync(Guid id, string name) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var service = sp.GetRequiredService<IContentService>();
            var page = await service.GetContentAsync(new GetContentParameters { Id = id, IncludeUnpublished = true });
            page!.Name = name;
            var result = await service.SaveContentAsync(new SaveContentParameters { Content = page, SaveUnpublishedOnly = true });
            Assert.True(result.Success, string.Join("; ", result.Messages.Select(m => m.Message)));
            return true;
        });

    private async Task<string> LiveUrlAsync(Guid id) =>
        ContentUrl.SiteRelative((await site.Data.GetPageAsync(id))!) ?? throw new InvalidOperationException("No URL");
}
