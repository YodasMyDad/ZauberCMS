using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Parameters;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// Publish with descendants… (UI redesign R3.13, RV-31; UI-UX guide §6.6; mock-ups workspace/c19-a…c19-f): the first
/// item of the Save and publish ▾ on any saved page. Our confirm, with "Include unpublished pages" off; Cancel first and
/// focused, the verb primary; once pressed it stays open, then sums up what it published, what it could not and what it
/// left unpublished, with Close. When the page itself can't be published (its parent isn't), nothing is (c19-d). At
/// 390 it is full width at the top (c19-e, c19-f). Its tests add pages of their own under Legal, so they run with the
/// tree tests that do (TreeDataChangesCollection).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class PublishTests(AdminSite site)
{
    private const string Footer = ".zauber-ws > .zauber-footer-actions";
    private const string MenuToggle = Footer + " .zauber-publish-toggle";
    private const string Menu = Footer + " .zauber-publish-menu";
    private const string Dialog = ".rz-dialog.zauber-dlg-run";

    [Fact]
    public async Task Publish_with_descendants_publishes_children()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var top = await site.Data.CreatePageAsync($"Branch {suffix}", site.Data.LegalId);
        var live = await site.Data.CreatePageAsync($"Branch live {suffix}", top.Id);
        var draft = await site.Data.CreatePageAsync($"Branch draft {suffix}", top.Id, published: false);
        var under = await site.Data.CreatePageAsync($"Branch under draft {suffix}", draft.Id, published: false);
        try
        {
            // Saved changes over the top page and over its published child, waiting to be published
            await SaveDraftAsync(top.Id, $"Branch {suffix}, changed");
            await SaveDraftAsync(live.Id, $"Branch live {suffix}, changed");

            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenAsync(context, top.Id);

            // c19-a: the confirm (the page by the name the editor shows, its saved draft's), its option off, Cancel
            // first and focused, the verb primary; Cancel publishes nothing
            var dialog = await OpenDialogAsync(page);
            await Assertions.Expect(dialog.Locator(".zauber-page-title"))
                .ToHaveTextAsync($"Publish 'Branch {suffix}, changed' and the pages under it?");
            await Assertions.Expect(dialog).ToContainTextAsync(
                $"Branch {suffix}, changed and every published page under it go live with their saved changes.");
            var include = dialog.GetByRole(AriaRole.Checkbox, new() { Name = "Include unpublished pages" });
            await Assertions.Expect(include).Not.ToBeCheckedAsync();
            var cancel = dialog.GetByRole(AriaRole.Button, new() { Name = "Cancel" });
            var verb = dialog.GetByRole(AriaRole.Button, new() { Name = "Publish with descendants" });
            await Assertions.Expect(cancel).ToBeFocusedAsync();
            await Assertions.Expect(verb).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("rz-primary"));
            Assert.Equal(480, (await SettledBoxAsync(dialog)).Width, 1);
            var axe = await AxeReport.RunAsync(dialog);
            Assert.True(axe.Count == 0, "axe: " + string.Join("; ", axe.Select(v => v.Rule + " " + v.Help)));
            await cancel.ClickAsync();
            await Assertions.Expect(page.Locator(Dialog)).ToHaveCountAsync(0);
            Assert.NotNull((await site.Data.GetPageAsync(live.Id))!.UnpublishedContent);

            // c19-b, c19-c: published, then the summary: the top page and its published child, the draft and the page
            // under it left unpublished; Close, focused, closes it
            dialog = await OpenDialogAsync(page);
            await dialog.GetByRole(AriaRole.Button, new() { Name = "Publish with descendants" }).ClickAsync();
            await Assertions.Expect(dialog.Locator(".zauber-page-title")).ToHaveTextAsync("Publishing finished");
            await Assertions.Expect(dialog.Locator(".zauber-dlg-done > span")).ToHaveTextAsync(
                $"Branch {suffix}, changed and 1 page under it published");
            await Assertions.Expect(dialog.Locator(".zauber-dlg-group")).ToHaveTextAsync(["Left unpublished (2)"]);
            await Assertions.Expect(dialog.Locator(".zauber-dlg-row-name"))
                .ToHaveTextAsync([$"Branch draft {suffix}", $"Branch under draft {suffix}"]);
            await Assertions.Expect(dialog.GetByRole(AriaRole.Button, new() { Name = "Cancel" })).ToHaveCountAsync(0);
            var close = dialog.GetByRole(AriaRole.Button, new() { Name = "Close" });
            await Assertions.Expect(close).ToBeFocusedAsync();
            Assert.Equal(560, (await SettledBoxAsync(dialog)).Width, 1);
            axe = await AxeReport.RunAsync(dialog);
            Assert.True(axe.Count == 0, "axe: " + string.Join("; ", axe.Select(v => v.Rule + " " + v.Help)));
            await close.ClickAsync();
            await Assertions.Expect(page.Locator(Dialog)).ToHaveCountAsync(0);

            var storedTop = await site.Data.GetPageAsync(top.Id);
            var storedLive = await site.Data.GetPageAsync(live.Id);
            Assert.Equal($"Branch {suffix}, changed", storedTop!.Name);
            Assert.Null(storedTop.UnpublishedContent);
            Assert.Equal($"Branch live {suffix}, changed", storedLive!.Name);
            Assert.Null(storedLive.UnpublishedContent);
            Assert.False((await site.Data.GetPageAsync(draft.Id))!.Published);
            Assert.False((await site.Data.GetPageAsync(under.Id))!.Published);
            // The editor shows what is stored now: published, nothing over it
            await Assertions.Expect(page.Locator(".zauber-ws-name .zauber-status-badge")).ToHaveTextAsync("Published");

            // c19-d: under a page that isn't published, nothing is, and the dialog names that page as a link to it
            var underPage = await OpenAsync(context, under.Id);
            dialog = await OpenDialogAsync(underPage);
            await dialog.GetByRole(AriaRole.Button, new() { Name = "Publish with descendants" }).ClickAsync();
            await Assertions.Expect(dialog.Locator(".zauber-page-title")).ToHaveTextAsync("Nothing was published");
            await Assertions.Expect(dialog.GetByRole(AriaRole.Alert)).ToHaveTextAsync(
                $"Branch under draft {suffix} can't be published because its parent page, Branch draft {suffix}, isn't published. Publish that page first.");
            await Assertions.Expect(dialog.GetByRole(AriaRole.Link, new() { Name = $"Branch draft {suffix}" }))
                .ToHaveAttributeAsync("href", $"/admin/content/updatecontent/{draft.Id}");
            await dialog.GetByRole(AriaRole.Button, new() { Name = "Close" }).ClickAsync();
            Assert.False((await site.Data.GetPageAsync(under.Id))!.Published);

            // With unpublished pages included, the draft and the page under it are published too
            dialog = await OpenDialogAsync(page);
            // Ticked by a click (the circuit draws the tick, so it is waited for, not checked at once)
            var includeBox = dialog.GetByRole(AriaRole.Checkbox, new() { Name = "Include unpublished pages" });
            await includeBox.ClickAsync();
            await Assertions.Expect(includeBox).ToBeCheckedAsync();
            await dialog.GetByRole(AriaRole.Button, new() { Name = "Publish with descendants" }).ClickAsync();
            await Assertions.Expect(dialog.Locator(".zauber-dlg-done > span")).ToHaveTextAsync(
                $"Branch {suffix}, changed and 3 pages under it published");
            await Assertions.Expect(dialog.Locator(".zauber-dlg-group")).ToHaveCountAsync(0);
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(page.Locator(Dialog)).ToHaveCountAsync(0);
            Assert.True((await site.Data.GetPageAsync(draft.Id))!.Published);
            Assert.True((await site.Data.GetPageAsync(under.Id))!.Published);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(top.Id);
        }
    }

    // c19-b, ZA-901: while it runs the dialog says so, page by page: its running title, the progress over the bar, the
    // verb busy, no Cancel. On SQLite the work never yielded, so the dialog kept its question until the summary
    [Fact]
    public async Task Publish_with_descendants_shows_its_progress()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var top = await site.Data.CreatePageAsync($"Progress branch {suffix}", site.Data.LegalId);
        for (var i = 0; i < 12; i++)
        {
            await site.Data.CreatePageAsync($"Progress draft {i} {suffix}", top.Id, published: false);
        }

        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenAsync(context, top.Id);
            var dialog = await OpenDialogAsync(page);
            var include = dialog.GetByRole(AriaRole.Checkbox, new() { Name = "Include unpublished pages" });
            await include.ClickAsync();
            await Assertions.Expect(include).ToBeCheckedAsync();

            // Every state the dialog shows is recorded as it is drawn, however short
            await page.EvaluateAsync("""
                () => {
                  window.__zauberSeen = [];
                  const dialog = document.querySelector('.rz-dialog.zauber-dlg-run');
                  const note = () => {
                    const progress = dialog.querySelector('.zauber-dlg-progress');
                    if (!progress) return;
                    const bar = dialog.querySelector('[role=progressbar]');
                    window.__zauberSeen.push({
                      title: dialog.querySelector('.zauber-page-title')?.textContent.trim(),
                      text: progress.querySelector('[role=status] span')?.textContent.trim(),
                      valueText: bar?.getAttribute('aria-valuetext'),
                      label: bar?.getAttribute('aria-label'),
                      buttons: [...dialog.querySelectorAll('.zauber-dlg-btns button')].map(b => b.textContent.trim()),
                      busy: dialog.querySelector('.zauber-dlg-btns button')?.getAttribute('aria-busy')
                    });
                  };
                  new MutationObserver(note).observe(dialog, { subtree: true, childList: true, characterData: true, attributes: true });
                }
                """);
            await dialog.GetByRole(AriaRole.Button, new() { Name = "Publish with descendants" }).ClickAsync();
            await Assertions.Expect(dialog.Locator(".zauber-dlg-done > span")).ToHaveTextAsync(
                $"Progress branch {suffix} and 12 pages under it published", new() { Timeout = 30000 });

            var seen = await page.EvaluateAsync<Seen[]>("() => window.__zauberSeen");
            Assert.NotEmpty(seen);
            Assert.All(seen, s =>
            {
                Assert.Equal($"Publishing 'Progress branch {suffix}' and the pages under it", s.Title);
                Assert.Equal("Publishing progress", s.Label);
                Assert.Equal("true", s.Busy);
                Assert.DoesNotContain("Cancel", s.Buttons);
            });
            var pages = seen.Select(s => s.Text).Where(t => !string.IsNullOrEmpty(t)).Distinct().ToList();
            Assert.Contains(pages, t => System.Text.RegularExpressions.Regex.IsMatch(t!, @"^Publishing page \d+ of 13…$"));
            Assert.Contains(seen, s => s.ValueText is { } v && System.Text.RegularExpressions.Regex.IsMatch(v, @"^\d+ of 13 pages$"));
        }
        finally
        {
            await site.Data.DeletePageAsync(top.Id);
        }
    }

    // One state the dialog was drawn in while it ran
    private sealed class Seen
    {
        public string? Title { get; set; }
        public string? Text { get; set; }
        public string? ValueText { get; set; }
        public string? Label { get; set; }
        public string[] Buttons { get; set; } = [];
        public string? Busy { get; set; }
    }

    // c19-e, c19-f: at 390 the dialog is full width at the top, its buttons stacked full width, the verb on top
    [Fact]
    public async Task Publish_with_descendants_is_full_width_at_the_top_at_390()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var top = await site.Data.CreatePageAsync($"Narrow branch {suffix}", site.Data.LegalId);
        await site.Data.CreatePageAsync($"Narrow draft {suffix}", top.Id, published: false);
        try
        {
            await using var context = await site.NewContextAsync(390, 844);
            var page = await OpenAsync(context, top.Id);
            var dialog = await OpenDialogAsync(page);
            var box = (await SettledBoxAsync(dialog));
            Assert.Equal(0, box.X, 0.5);
            Assert.Equal(0, box.Y, 0.5);
            Assert.Equal(390, box.Width, 0.5);
            var cancel = (await dialog.GetByRole(AriaRole.Button, new() { Name = "Cancel" }).BoundingBoxAsync())!;
            var verb = (await dialog.GetByRole(AriaRole.Button, new() { Name = "Publish with descendants" }).BoundingBoxAsync())!;
            Assert.True(verb.Y < cancel.Y, "The verb on top");
            Assert.True(cancel.Height >= 44 && verb.Height >= 44, "44px targets");

            await dialog.GetByRole(AriaRole.Button, new() { Name = "Publish with descendants" }).ClickAsync();
            await Assertions.Expect(dialog.Locator(".zauber-dlg-group")).ToHaveTextAsync(["Left unpublished (1)"]);
            box = (await SettledBoxAsync(dialog));
            Assert.Equal(390, box.Width, 0.5);
            Assert.Equal(0, box.Y, 0.5);
            var axe = await AxeReport.RunAsync(dialog);
            Assert.True(axe.Count == 0, "axe: " + string.Join("; ", axe.Select(v => v.Rule + " " + v.Help)));
        }
        finally
        {
            await site.Data.DeletePageAsync(top.Id);
        }
    }

    private static async Task<IPage> OpenAsync(IBrowserContext context, Guid id)
    {
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{id}");
        await page.Locator(".zauber-ws-head input.zauber-name-input").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
        return page;
    }

    // The ▾, then its first item, Publish with descendants…
    private static async Task<ILocator> OpenDialogAsync(IPage page)
    {
        await page.Locator(MenuToggle).ClickAsync();
        var first = page.Locator(Menu).GetByRole(AriaRole.Menuitem).First;
        await Assertions.Expect(first).ToHaveAccessibleNameAsync("Publish with descendants…");
        await first.ClickAsync();
        var dialog = page.Locator(Dialog);
        await Assertions.Expect(dialog).ToBeVisibleAsync();
        return dialog;
    }

    // Where the dialog is once Radzen's opening animation (a scale from the centre) has ended
    private static async Task<LocatorBoundingBoxResult> SettledBoxAsync(ILocator dialog)
    {
        var box = (await dialog.BoundingBoxAsync())!;
        for (var tries = 0; tries < 30; tries++)
        {
            await Task.Delay(100);
            var next = (await dialog.BoundingBoxAsync())!;
            if (Math.Abs(next.Width - box.Width) < 0.5 && Math.Abs(next.Y - box.Y) < 0.5)
            {
                return next;
            }

            box = next;
        }

        return box;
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
}
