using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Components.Editors;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// The rich text editors and their panels (UI redesign R3.17, R3.18; mock-ups editors/e07-a…d, e08-a, e10-a, e10-b): the
/// Radzen editor's Insert link (a page from the tree, "Add") and Insert image (the media tree, Close), saved and shown
/// again; an existing link's panel ("Update") and its "Switch to Content?" confirm; the ZauberCMS editor's block format
/// button named by what it shows (ZA-654). Each test makes its own type and page under Legal, so the class runs with
/// the tests that add pages (TreeDataChangesCollection).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class RichTextTests(AdminSite site)
{
    [Fact]
    public async Task Insert_link_and_media_and_save()
    {
        var made = await EditorTestPage.CreateAsync(site, "Rich text links",
            new EditorTestProperty("Body text", "bodyText", new RichTextEditorProperty(), null, "<p>Read about us</p>"));
        IBrowserContext? context = null;
        var passed = false;
        try
        {
            context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, made);
            var editor = page.Locator(".zauber-html-editor");
            var content = editor.Locator(".rz-html-editor-content");

            // "about us" selected, then Insert link: the panel opens on Content, its main button "Add", off until a page
            await content.Locator("p").ClickAsync();
            await page.EvaluateAsync("""
                () => { const p = document.querySelector('.zauber-html-editor .rz-html-editor-content p');
                        const t = p.firstChild; const r = document.createRange();
                        r.setStart(t, 5); r.setEnd(t, 13);
                        const s = getSelection(); s.removeAllRanges(); s.addRange(r); }
                """);
            await editor.Locator("button[title^='Insert link']").ClickAsync();
            var panel = page.Locator("[data-zauber-panel]");
            await Assertions.Expect(panel).ToHaveCountAsync(1);
            await Assertions.Expect(panel.Locator(".zauber-link-type .rz-state-active")).ToHaveTextAsync("Content");
            var add = panel.Locator(".zauber-footer-actions button[type=submit]");
            await Assertions.Expect(add.Locator(".zauber-btn-face").First).ToHaveTextAsync("Add");
            await Assertions.Expect(add).ToBeDisabledAsync();

            // Manual and back with only the selected text there: nothing typed, so nothing is asked
            await panel.Locator(".zauber-link-type [role=radio]").Last.ClickAsync();
            await Assertions.Expect(panel.Locator("input[name=contentLinkText]")).ToHaveValueAsync("about us");
            await panel.Locator(".zauber-link-type [role=radio]").First.ClickAsync();
            await Assertions.Expect(panel.Locator(".zauber-link-type .rz-state-active")).ToHaveTextAsync("Content");
            Assert.Equal(0, await page.Locator(".rz-dialog.zauber-dlg").CountAsync());

            // The page chosen in the tree shows on the picked-item card, with its address, under "Selected"
            await ExpandAsync(page, panel, "Home");
            await panel.Locator(".zauber-tree-name[title='About us']").ClickAsync();
            var card = panel.Locator(".zauber-picked");
            await Assertions.Expect(card.Locator(".zauber-picked-name")).ToHaveTextAsync("About us");
            await Assertions.Expect(card.Locator(".zauber-picked-meta")).ToHaveTextAsync("/about-us");
            Assert.Empty(await AxeReport.RunAsync(panel));
            await add.ClickAsync();
            await Assertions.Expect(panel).ToHaveCountAsync(0);
            var link = content.Locator("a");
            await Assertions.Expect(link).ToHaveTextAsync("about us");
            await Assertions.Expect(link).ToHaveAttributeAsync("href", "/about-us");

            // Insert image: the media tree in a card and Close; one click on an image inserts it and closes the panel
            await content.Locator("p").ClickAsync();
            await page.Keyboard.PressAsync("End");
            await editor.Locator("button[title='Insert image']").ClickAsync();
            await Assertions.Expect(panel).ToHaveCountAsync(1);
            await Assertions.Expect(panel.Locator(".zauber-footer-actions button")).ToHaveTextAsync(["Close"]);
            Assert.Empty(await AxeReport.RunAsync(panel));
            await ExpandAsync(page, panel, "Images");
            await panel.Locator(".zauber-tree-name[title='hero-banner']").Or(panel.Locator(".zauber-tree-name[title='hero-banner.png']"))
                .First.ClickAsync();
            await Assertions.Expect(panel).ToHaveCountAsync(0);
            await Assertions.Expect(content.Locator("img")).ToHaveCountAsync(1);

            // Saved, and shown again after a reload
            await SaveAsync(page);
            var stored = await made.ValueAsync("bodyText");
            Assert.Contains("href=\"/about-us\"", stored);
            Assert.Contains($"data-media-id=\"{site.Data.HeroImageId}\"", stored);
            await page.ReloadAsync();
            await OpenedAsync(page);
            await Assertions.Expect(content.Locator("a[href='/about-us']")).ToHaveTextAsync("about us");
            await Assertions.Expect(content.Locator($"img[data-media-id='{site.Data.HeroImageId}']")).ToHaveCountAsync(1);
            await AdminPage.AssertNoErrorAsync(page);
            passed = true;
        }
        finally
        {
            await FinishAsync(made, context, passed);
        }
    }

    [Fact]
    public async Task An_existing_link_says_Update_and_switching_to_Content_asks_first()
    {
        var made = await EditorTestPage.CreateAsync(site, "Rich text update",
            new EditorTestProperty("Body text", "bodyText", new RichTextEditorProperty(), null,
                "<p>Please <a href=\"/studio/careers\">join the studio</a> today.</p>"));
        IBrowserContext? context = null;
        var passed = false;
        try
        {
            context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, made);
            var editor = page.Locator(".zauber-html-editor");

            // The cursor in the link: its panel opens on Manual with the link's address and text, its button "Update"
            await editor.Locator(".rz-html-editor-content a").ClickAsync();
            await editor.Locator("button[title^='Insert link']").ClickAsync();
            var panel = page.Locator("[data-zauber-panel]");
            await Assertions.Expect(panel.Locator(".zauber-link-type .rz-state-active")).ToHaveTextAsync("Manual");
            await Assertions.Expect(panel.Locator("input[name=contentLinkUrl]")).ToHaveValueAsync("/studio/careers");
            await Assertions.Expect(panel.Locator(".zauber-footer-actions button[type=submit] .zauber-btn-face").First)
                .ToHaveTextAsync("Update");

            // Content, with that address there: our confirm asks first (no browser dialog), the focus on Cancel
            var browserDialog = false;
            page.Dialog += (_, dialog) => { browserDialog = true; _ = dialog.DismissAsync(); };
            await panel.Locator(".zauber-link-type [role=radio]").First.ClickAsync();
            var confirm = page.Locator(".rz-dialog.zauber-dlg");
            await Assertions.Expect(confirm.Locator("h2")).ToHaveTextAsync("Switch to Content?");
            await Assertions.Expect(confirm.GetByRole(AriaRole.Button, new() { Name = "Cancel" })).ToBeFocusedAsync();
            Assert.Empty(await AxeReport.RunAsync(confirm));

            // Cancel keeps Manual and the address; asked again, Switch to Content clears them and shows the tree
            await confirm.GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();
            await Assertions.Expect(confirm).ToHaveCountAsync(0);
            await Assertions.Expect(panel.Locator(".zauber-link-type .rz-state-active")).ToHaveTextAsync("Manual");
            await Assertions.Expect(panel.Locator("input[name=contentLinkUrl]")).ToHaveValueAsync("/studio/careers");
            await panel.Locator(".zauber-link-type [role=radio]").First.ClickAsync();
            await confirm.GetByRole(AriaRole.Button, new() { Name = "Switch to Content" }).ClickAsync();
            await Assertions.Expect(panel.Locator(".zauber-link-type .rz-state-active")).ToHaveTextAsync("Content");
            await Assertions.Expect(panel.Locator(".zauber-link-tree .rz-tree")).ToHaveCountAsync(1);
            await panel.Locator(".zauber-link-type [role=radio]").Last.ClickAsync();
            await Assertions.Expect(panel.Locator("input[name=contentLinkUrl]")).ToHaveValueAsync(string.Empty);
            Assert.False(browserDialog, "The browser's own confirm was shown");
            await AdminPage.AssertNoErrorAsync(page);
            passed = true;
        }
        finally
        {
            await FinishAsync(made, context, passed);
        }
    }

    // ZA-869: a link in the Radzen editor's text was the browser's own blue (#0000EE), 2.3:1 on the dark surface; it is
    // the accent's text colour, as links are elsewhere in the admin (guide §4.1, color-accent-text)
    [Fact]
    public async Task ZA869_a_link_in_the_editor_keeps_its_contrast_in_dark()
    {
        var made = await EditorTestPage.CreateAsync(site, "Rich text dark link",
            new EditorTestProperty("Body text", "bodyText", new RichTextEditorProperty(), null,
                "<p>Read <a href=\"/journal\">the journal</a>.</p>"));
        IBrowserContext? context = null;
        var passed = false;
        try
        {
            context = await site.NewContextAsync(1440, 900);
            await context.AddCookiesAsync([AdminThemes.DarkCookie(site.BaseUrl)]);
            var page = await context.NewPageAsync();
            await OpenAsync(page, made);
            var colours = await page.Locator(".zauber-html-editor .rz-html-editor-content a").EvaluateAsync<string[]>("""
                a => { const probe = document.createElement('span'); probe.style.color = 'var(--zauber-color-accent-text)';
                       document.body.appendChild(probe); const want = getComputedStyle(probe).color; probe.remove();
                       return [getComputedStyle(a).color, want]; }
                """);
            Assert.Equal(colours[1], colours[0]);
            Assert.Empty(await AxeReport.RunRulesAsync(page, "color-contrast"));
            passed = true;
        }
        finally
        {
            await FinishAsync(made, context, passed);
        }
    }

    // ZA-654: ZauberCMS.RTE's block format button showed "Paragraph" but was named "Headings" (axe
    // label-content-name-mismatch, WCAG 2.5.3, on every screen with the editor). It is named by what it shows first
    [Fact]
    public async Task ZA654_the_block_format_button_is_named_by_the_block_it_shows()
    {
        var made = await EditorTestPage.CreateAsync(site, "Rich text headings",
            new EditorTestProperty("Introduction", "introduction", new ZauberCMSEditorProperty(), null,
                "<p>Fenwick Hale is a small practice.</p><h2>Our work</h2>"));
        IBrowserContext? context = null;
        var passed = false;
        try
        {
            context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, made);
            var trigger = page.Locator(".zauber-zrte .rte-dropdown-headings .rte-dropdown-trigger");
            await Assertions.Expect(trigger.Locator(".rte-dropdown-label")).ToHaveTextAsync("Paragraph");
            await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-label", "Paragraph, headings");
            Assert.Empty(await AxeReport.RunRulesAsync(page, "label-content-name-mismatch"));

            // The cursor in the heading: the button shows H2 and is named by it
            await page.Locator(".zauber-zrte .rte-content h2").ClickAsync();
            await Assertions.Expect(trigger.Locator(".rte-dropdown-label")).ToHaveTextAsync("H2");
            await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-label", "H2, headings");
            Assert.Empty(await AxeReport.RunRulesAsync(page, "label-content-name-mismatch"));
            passed = true;
        }
        finally
        {
            await FinishAsync(made, context, passed);
        }
    }

    // Opens a node of the panel's tree when it is closed, and waits for its first child
    private static async Task ExpandAsync(IPage page, ILocator panel, string name)
    {
        var row = panel.Locator(".rz-treenode-content").Filter(new() { Has = page.Locator($".zauber-tree-name[title='{name}']") });
        await row.WaitForAsync();
        if (await row.GetAttributeAsync("aria-expanded") != "true")
        {
            await row.Locator(".rz-tree-toggler").ClickAsync();
        }

        await page.WaitForFunctionAsync(
            "r => r.getAttribute('aria-expanded') === 'true' && r.closest('li').querySelector('ul .rz-treenode-content')",
            await row.ElementHandleAsync());
    }

    private static async Task OpenAsync(IPage page, EditorTestPage made)
    {
        await AdminPage.GotoAsync(page, made.EditorUrl);
        await OpenedAsync(page);
    }

    private static async Task OpenedAsync(IPage page)
    {
        await page.Locator("input.zauber-name-field").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
    }

    private static async Task SaveAsync(IPage page)
    {
        var footer = page.Locator(".zauber-footer-actions").Last;
        await footer.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast.ok")).ToHaveCountAsync(1);
    }

    private static async Task FinishAsync(EditorTestPage made, IBrowserContext? context, bool passed)
    {
        var left = await made.RemoveAsync();
        if (context != null)
        {
            await context.DisposeAsync();
        }

        Assert.True(!passed || left.Count == 0, "The test's data was not all removed: " + string.Join("; ", left));
    }
}
