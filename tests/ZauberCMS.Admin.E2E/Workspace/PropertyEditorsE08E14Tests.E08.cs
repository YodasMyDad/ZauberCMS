using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Components.Editors;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// E08 (mock-up <c>editors/e08-a</c>): the ZauberCMS editor and the code editor, changed in the browser, saved, and shown
/// again after a reload. TinyMCE loads its script from TinyMCE's cloud, so it is not run here (its states are bUnit's
/// <c>TinyMceVisualStateTests</c>); the Radzen editor's save is <c>RichTextTests.Insert_link_and_media_and_save</c>.
/// </summary>
public partial class PropertyEditorsE08E14Tests
{
    [Fact]
    public async Task Zauber_editor_saves_and_reloads()
    {
        var made = await EditorTestPage.CreateAsync(site, "E08 Zauber editor",
            new EditorTestProperty("Introduction", "introduction", new ZauberCMSEditorProperty(), null,
                "<p>Fenwick Hale is a small practice.</p>"));
        IBrowserContext? context = null;
        var passed = false;
        try
        {
            (context, var page) = await OpenAsync(made);
            var text = page.Locator(".zauber-zrte .rte-content");
            await Assertions.Expect(text).ToHaveAttributeAsync("aria-label", "Introduction");
            await text.Locator("p").ClickAsync();
            await page.Keyboard.PressAsync("End");
            await page.Keyboard.TypeAsync(" We rework old homes.");
            await SaveAsync(page);
            Assert.Contains("We rework old homes.", await made.ValueAsync("introduction"));

            await ReloadAsync(page);
            await Assertions.Expect(page.Locator(".zauber-zrte .rte-content p"))
                .ToHaveTextAsync("Fenwick Hale is a small practice. We rework old homes.");
            await AdminPage.AssertNoErrorAsync(page);
            passed = true;
        }
        finally
        {
            await FinishAsync(made, context, passed);
        }
    }

    [Fact]
    public async Task Code_editor_saves_and_reloads()
    {
        var made = await EditorTestPage.CreateAsync(site, "E08 code editor",
            new EditorTestProperty("Embed code", "embedCode", new CodeEditorProperty(), """{"Language":"html","Height":200}""",
                "<div class=\"booking\"></div>"));
        IBrowserContext? context = null;
        var passed = false;
        try
        {
            (context, var page) = await OpenAsync(made);
            var monaco = page.Locator(".zauber-code-editor .monaco-editor");
            await monaco.Locator(".view-lines").ClickAsync();
            await page.Keyboard.PressAsync("Control+End");
            await page.Keyboard.TypeAsync("<p>Book</p>");
            await Assertions.Expect(monaco.Locator(".view-lines")).ToContainTextAsync("<p>Book</p>");
            await SaveAsync(page);
            Assert.Contains("<p>Book</p>", await made.ValueAsync("embedCode"));

            // Monaco's scripts come again with the page: its lines are drawn once they have
            await ReloadAsync(page);
            await Assertions.Expect(page.Locator(".zauber-code-editor .monaco-editor .view-lines"))
                .ToContainTextAsync("<p>Book</p>", new() { Timeout = 20_000 });
            await AdminPage.AssertNoErrorAsync(page);
            passed = true;
        }
        finally
        {
            await FinishAsync(made, context, passed);
        }
    }
}
