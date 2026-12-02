using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Seo.Interfaces;
using ZauberCMS.Core.Seo.Models;
using ZauberCMS.Core.Seo.Parameters;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// The content workspace's Info view (R3.10, R3.11, R3.20; UI-UX guide §7.4; mock-ups 04-workspace-info,
/// workspace/c06-*, c07-*): the page's addresses and the redirects to it, the version history with Compare and Restore
/// (Restore saves, never publishes, RV-26), General with Created … by, and the page's own fields saved with the page.
/// Each test makes its own page under Legal and deletes it.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class InfoViewTests(AdminSite site)
{
    private const string Info = ".zauber-info";
    private const string Links = "[data-zauber-info-card=links]";
    private const string History = "[data-zauber-info-card=history]";
    private const string General = "[data-zauber-info-card=general]";
    private const string PageCard = "[data-zauber-info-card=page]";
    private const string Badge = ".zauber-ws-head .zauber-ws-name .zauber-status-badge";
    private const string Footer = ".zauber-ws > .zauber-footer-actions";

    // A draft page's version 1 compared with its saved version 2 in the side panel (c07-a), then "Restore version 1"
    // from the panel's footer: the page has its first heading again, in the editor and stored
    [Fact]
    public async Task History_restore_rolls_back()
    {
        const string name = "Info restore";
        var created = await site.Data.CreatePageAsync(name, site.Data.LegalId, published: false);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenAsync(context, created.Id);
            await Heading(page).FillAsync("A second heading");
            await page.Locator($"{Footer} [data-zauber-save]").ClickAsync();
            await Assertions.Expect(page.Locator($"{Footer} [data-zauber-save]")).ToHaveAccessibleNameAsync("Saved");

            await ShowInfoAsync(page);
            var rows = page.Locator($"{History} .zauber-history > li");
            await Assertions.Expect(rows).ToHaveCountAsync(2);
            // Newest first: version 2 is Current and has no "…"; version 1 has Compare and Restore
            await Assertions.Expect(rows.Nth(0)).ToContainTextAsync("Version 2");
            await Assertions.Expect(rows.Nth(0)).ToContainTextAsync("Current");
            await Assertions.Expect(rows.Nth(0).Locator("button[aria-haspopup=menu]")).ToHaveCountAsync(0);
            await Assertions.Expect(rows.Nth(1)).ToContainTextAsync("Version 1");
            await Assertions.Expect(rows.Nth(1)).ToContainTextAsync("Ada Admin");

            await OpenRowMenuAsync(page, rows.Nth(1), "Actions for version 1");
            await Assertions.Expect(page.Locator(".is-row-menu .rz-navigation-item-text")).ToHaveTextAsync(["Compare", "Restore"]);
            await page.Locator(".is-row-menu").GetByRole(AriaRole.Menuitem, new() { Name = "Compare" }).ClickAsync();

            // The comparison (c07-a): the two versions' cards, the heading's change, Close and Restore version 1
            var panel = page.Locator("[data-zauber-panel]").Last;
            await Assertions.Expect(panel.GetByRole(AriaRole.Heading, new() { Name = "Version comparison" })).ToBeVisibleAsync();
            await Assertions.Expect(panel.Locator(".zauber-cmp-versions .zauber-box-title"))
                .ToHaveTextAsync(new[] { new Regex("^Version 1$"), new Regex("^Version 2\\s*Current$") });
            var change = panel.Locator(".zauber-prop", new() { Has = page.Locator("h4", new() { HasText = "heading" }) });
            await Assertions.Expect(change.Locator(".zauber-cmp-value").First).ToContainTextAsync(name);
            await Assertions.Expect(change.Locator(".zauber-cmp-value.is-new")).ToContainTextAsync("A second heading");
            await panel.GetByRole(AriaRole.Button, new() { Name = "Restore version 1" }).ClickAsync();

            // Restored: the toast, the editor's heading and the stored page; a page never published stays so
            await Assertions.Expect(page.Locator(".zauber-toast").Filter(new() { HasText = "Version 1 restored" })).ToBeVisibleAsync();
            var stored = await site.Data.GetPageAsync(created.Id);
            Assert.Equal(name, Value(stored!, "heading"));
            Assert.False(stored!.Published);
            await page.Locator(".zauber-viewbar").GetByRole(AriaRole.Radio, new() { Name = "Content" }).ClickAsync();
            await Assertions.Expect(Heading(page)).ToHaveValueAsync(name);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(created.Id);
        }
    }

    // RV-26: Restore on a published page saves the version as its draft; the live page stays as it was, and the
    // workspace says "Published, with changes"
    [Fact]
    public async Task Restore_on_published_page_saves_a_draft_only()
    {
        const string name = "Info published restore";
        var created = await site.Data.CreatePageAsync(name, site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenAsync(context, created.Id);
            await Heading(page).FillAsync("Published again");
            await page.Locator($"{Footer} .zauber-publish-main").ClickAsync();
            await Assertions.Expect(page.Locator($"{Footer} .zauber-publish-main")).ToHaveAccessibleNameAsync("Published");
            await Assertions.Expect(page.Locator(Badge)).ToHaveTextAsync("Published");

            await ShowInfoAsync(page);
            var rows = page.Locator($"{History} .zauber-history > li");
            await Assertions.Expect(rows).ToHaveCountAsync(2);
            await Assertions.Expect(rows.Nth(1).Locator(".zauber-status-badge")).ToHaveTextAsync("Published");
            await OpenRowMenuAsync(page, rows.Nth(1), "Actions for version 1");
            await page.Locator(".is-row-menu").GetByRole(AriaRole.Menuitem, new() { Name = "Restore" }).ClickAsync();

            await Assertions.Expect(page.Locator(".zauber-toast").Filter(new() { HasText = "Version 1 restored" })).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator(Badge)).ToHaveTextAsync("Published, with changes");
            await Assertions.Expect(page.Locator($"{General} .zauber-status-badge")).ToHaveTextAsync("Published, with changes");
            var stored = await site.Data.GetPageAsync(created.Id);
            Assert.True(stored!.Published);
            Assert.Equal("Published again", Value(stored, "heading"));
            Assert.Equal(name, Value(stored.UnpublishedContent!.JsonContent, "heading"));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(created.Id);
        }
    }

    // Links (c06-a): the page's address with Copy link, and a redirect to it with its code and date; its "…" has Edit
    // and Delete, and Delete asks first, then the redirect is gone
    [Fact]
    public async Task Links_show_redirects_for_page()
    {
        var created = await site.Data.CreatePageAsync("Info links", site.Data.LegalId);
        var redirect = await SaveRedirectAsync(new SeoRedirect
        {
            Name = "Old info links", FromUrl = "/old-info-links", ToUrl = "/" + created.Url, IsPermanent = true
        });
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            await context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
            var page = await OpenAsync(context, created.Id);
            await ShowInfoAsync(page);

            var address = page.Locator($"{Links} [data-zauber-link]");
            await Assertions.Expect(address).ToHaveCountAsync(1);
            await Assertions.Expect(address.Locator("a")).ToHaveAttributeAsync("href", new Regex($"/{Regex.Escape(created.Url!)}$"));
            await Assertions.Expect(address.Locator(".zauber-link-culture")).Not.ToBeEmptyAsync();
            await address.GetByRole(AriaRole.Button, new() { Name = "Copy link" }).ClickAsync();
            await Assertions.Expect(address.GetByRole(AriaRole.Button, new() { Name = "Link copied" })).ToBeVisibleAsync();
            Assert.EndsWith("/" + created.Url, await page.EvaluateAsync<string>("() => navigator.clipboard.readText()"));

            var row = page.Locator($"{Links} [data-zauber-redirect=\"{redirect.Id}\"]");
            await Assertions.Expect(row).ToContainTextAsync("/old-info-links redirects here");
            await Assertions.Expect(row.Locator(".zauber-link-culture")).ToHaveTextAsync(new Regex("^301 · since \\d{1,2} \\w{3} \\d{4}"));
            await OpenRowMenuAsync(page, row, "Actions for redirect /old-info-links");
            await Assertions.Expect(page.Locator(".is-row-menu .rz-navigation-item-text")).ToHaveTextAsync(["Edit", "Delete"]);
            await Assertions.Expect(page.Locator(".is-row-menu .zauber-menu-item--danger")).ToContainTextAsync("Delete");

            // Escape closes the menu and gives the focus back to its "…" (guide §9)
            var more = row.GetByRole(AriaRole.Button, new() { Name = "Actions for redirect /old-info-links" });
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(page.Locator(".is-row-menu")).ToBeHiddenAsync();
            await Assertions.Expect(more).ToHaveAttributeAsync("aria-expanded", "false");
            await Assertions.Expect(more).ToBeFocusedAsync();

            await OpenRowMenuAsync(page, row, "Actions for redirect /old-info-links");
            await page.Locator(".is-row-menu").GetByRole(AriaRole.Menuitem, new() { Name = "Delete" }).ClickAsync();

            // The one confirm (guide §6.6): Cancel first and focused, a red Delete
            var confirm = page.Locator(".rz-dialog-confirm");
            await Assertions.Expect(confirm).ToContainTextAsync("Delete the redirect from /old-info-links?");
            await Assertions.Expect(confirm.GetByRole(AriaRole.Button, new() { Name = "Cancel" })).ToBeFocusedAsync();
            await confirm.GetByRole(AriaRole.Button, new() { Name = "Delete" }).ClickAsync();
            await Assertions.Expect(row).ToHaveCountAsync(0);
            Assert.Empty(await RedirectsToAsync(created.Id));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteRedirectAsync(redirect.Id);
            await site.Data.DeletePageAsync(created.Id);
        }
    }

    // R3.11: General says who created the page and who saved it last, under each date
    [Fact]
    public async Task Shows_created_by()
    {
        var created = await site.Data.CreatePageAsync("Info created by", site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenAsync(context, created.Id);
            await ShowInfoAsync(page);

            var general = page.Locator(General);
            await Assertions.Expect(general.GetByRole(AriaRole.Heading, new() { Name = "General" })).ToBeVisibleAsync();

            // ZA-890: the cards start space-6 (24px) under the band, as drawn (04); the empty error summary added a
            // space-5 step over them
            var gap = await page.EvaluateAsync<double>(
                "() => document.querySelector('[data-zauber-info-card=links]').getBoundingClientRect().top - " +
                "document.querySelector('.zauber-ws-scroll').getBoundingClientRect().top");
            Assert.Equal(24, gap, 0.5);

            // ZA-891: every card has its 1px divider edge (guide §6.13), the Info view's and the tab cards'
            foreach (var card in new[] { Links, General, PageCard, ".zauber-tabcard[class*=zauber-box]" })
            {
                Assert.Equal("1px", await page.Locator(card).First.EvaluateAsync<string>("e => getComputedStyle(e).borderTopWidth"));
            }

            await Assertions.Expect(general.Locator("[data-zauber-info=created]"))
                .ToHaveTextAsync(new Regex("^\\d{1,2} \\w{3} \\d{4}, \\d{2}:\\d{2}\\s*by Ada Admin$"));
            await Assertions.Expect(general.Locator("[data-zauber-info=updated] .zauber-dl-sub")).ToHaveTextAsync("by Ada Admin");
            await Assertions.Expect(general.Locator(".zauber-mono")).ToHaveTextAsync(created.Id.ToString());
            await Assertions.Expect(general.Locator(".zauber-type-link")).ToContainTextAsync("Content page");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(created.Id);
        }
    }

    // R3.20: Template in General, and the Page card's URL and Hide from navigation, are saved with the page
    [Fact]
    public async Task Change_template_url_and_hide_from_nav_saves()
    {
        const string missing = "ZauberCMS.Components.Pages.MissingView";
        const string notFound = "ZauberCMS.Components.Pages.NotFound404";
        var before = await SetPageTypeViewsAsync([missing, notFound]);
        var created = await site.Data.CreatePageAsync("Info page fields", site.Data.LegalId);
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await OpenAsync(context, created.Id);
            await ShowInfoAsync(page);

            // Template, labelled so: the type's first view is the page's until another is chosen
            var template = page.Locator($"{General} .rz-dropdown");
            await Assertions.Expect(page.Locator($"{General} dt.is-field")).ToHaveTextAsync("Template");
            await Assertions.Expect(template).ToContainTextAsync("MissingView");
            await template.ClickAsync();
            await page.Locator(".rz-dropdown-item", new() { HasText = "NotFound404" }).ClickAsync();
            await Assertions.Expect(template).ToContainTextAsync("NotFound404");

            var url = page.Locator($"{PageCard} input[name=Url]");
            await url.FillAsync("info-page-fields-moved");
            await page.Locator($"{PageCard} .rz-switch").ClickAsync();
            await Assertions.Expect(page.Locator(".zauber-unsaved-status")).ToBeVisibleAsync();

            await page.Locator($"{Footer} .zauber-publish-main").ClickAsync();
            await Assertions.Expect(page.Locator($"{Footer} .zauber-publish-main")).ToHaveAccessibleNameAsync("Published");
            var stored = await site.Data.GetPageAsync(created.Id);
            Assert.Equal(notFound, stored!.ViewComponent);
            Assert.Equal("info-page-fields-moved", stored.Url);
            Assert.True(stored.HideFromNavigation);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(created.Id);
            await SetPageTypeViewsAsync(before);
        }
    }

    // WCAG 2.2 AA (guide §9): the Info view with a version's "…" open, the comparison open, in both themes; Info at 390
    // ZA-985: each person keeps their tone in the history (04-workspace-info: the accent's, the positive's or the
    // warning's tint, or the plain avatar), in both themes; the list view's avatar (the accent's tint, ContentListView)
    // no longer paints over them. The real history avatar takes each tone in turn and is measured against the tokens
    [Fact]
    public async Task ZA985_history_avatars_keep_their_tones_in_both_themes()
    {
        foreach (var dark in new[] { false, true })
        {
            await using var context = await site.NewContextAsync(1440, 900, dark: dark);
            var page = await OpenAsync(context, site.Data.LegalId);
            await ShowInfoAsync(page);
            var avatar = page.Locator($"{History} .zauber-history > li > .zauber-avatar").First;
            await avatar.WaitForAsync();

            var wrong = await avatar.EvaluateAsync<string[]>("""
                (avatar, dark) => {
                    const paint = el => { const s = getComputedStyle(el); return `${s.backgroundColor} on ${s.color}`; };
                    const placed = (html, pick) => {
                        const box = document.createElement('div');
                        box.innerHTML = html;
                        document.body.appendChild(box);
                        const found = paint(pick(box));
                        box.remove();
                        return found;
                    };
                    const token = (background, color) =>
                        placed(`<span style="background:${background};color:${color}"></span>`, b => b.firstElementChild);
                    const as = cls => { const was = avatar.className; avatar.className = cls; const found = paint(avatar); avatar.className = was; return found; };
                    const accent = dark
                        ? token('color-mix(in srgb, var(--zauber-color-accent) 22%, var(--zauber-color-surface))', 'var(--zauber-color-accent-text)')
                        : token('var(--zauber-color-accent-tint)', 'var(--zauber-color-on-accent-tint)');
                    const checks = [
                        ['accent', as('zauber-avatar is-small is-accent'), accent],
                        ['positive', as('zauber-avatar is-small is-positive'), token('var(--zauber-color-positive-tint)', 'var(--zauber-color-on-positive-tint)')],
                        ['warning', as('zauber-avatar is-small is-warning'), token('var(--zauber-color-warning-tint)', 'var(--zauber-color-on-warning-tint)')],
                        ['no tone', as('zauber-avatar is-small'), placed('<span class="zauber-avatar"></span>', b => b.firstElementChild)],
                        ['the list view\'s', placed('<span class="zauber-list-who"><span class="zauber-avatar is-small"></span></span>', b => b.querySelector('.zauber-avatar')),
                            token('var(--zauber-color-accent-tint)', 'var(--zauber-color-on-accent-tint)')]
                    ];
                    // The tones differ from each other, so a rule painting them all one way is seen
                    const tints = new Set(checks.slice(0, 4).map(c => c[2]));
                    const wrong = checks.filter(c => c[1] !== c[2]).map(c => `${c[0]}: ${c[1]}, expected ${c[2]}`);
                    return tints.size === 4 ? wrong : [...wrong, 'the four tones are not four colours'];
                }
                """, dark);
            Assert.True(wrong.Length == 0, $"{(dark ? "Dark" : "Light")}: {string.Join("; ", wrong)}");
        }
    }

    [Fact]
    public async Task Info_and_the_comparison_have_no_axe_violations()
    {
        var created = await site.Data.CreatePageAsync("Info axe", site.Data.LegalId, published: false);
        try
        {
            foreach (var dark in new[] { false, true })
            {
                await using var context = await site.NewContextAsync(1440, 900, dark: dark);
                var page = await OpenAsync(context, created.Id);
                if (!dark)
                {
                    await Heading(page).FillAsync("Info axe, saved");
                    await page.Locator($"{Footer} [data-zauber-save]").ClickAsync();
                    await Assertions.Expect(page.Locator($"{Footer} [data-zauber-save]")).ToHaveAccessibleNameAsync("Saved");
                }

                await ShowInfoAsync(page);
                var rows = page.Locator($"{History} .zauber-history > li");
                await OpenRowMenuAsync(page, rows.Nth(1), "Actions for version 1");
                var info = await AxeReport.RunAsync(page);
                Assert.True(info.Count == 0, $"Info ({(dark ? "dark" : "light")}): " + Describe(info));

                await page.Locator(".is-row-menu").GetByRole(AriaRole.Menuitem, new() { Name = "Compare" }).ClickAsync();
                await page.Locator("[data-zauber-panel] .zauber-cmp").WaitForAsync();
                var comparison = await AxeReport.RunAsync(page);
                Assert.True(comparison.Count == 0, $"The comparison ({(dark ? "dark" : "light")}): " + Describe(comparison));
            }

            await using (var narrow = await site.NewContextAsync(390, 844))
            {
                var page = await OpenAsync(narrow, created.Id);
                await ShowInfoAsync(page);
                var info = await AxeReport.RunAsync(page);
                Assert.True(info.Count == 0, "Info at 390: " + Describe(info));
            }
        }
        finally
        {
            await site.Data.DeletePageAsync(created.Id);
        }
    }

    private static string Describe(List<AxeViolation> violations) => string.Join(Environment.NewLine, violations.Select(v =>
        $"{v.Rule} ({v.Impact}): {v.Help} " + string.Join(" | ", v.Nodes.Select(n => $"{n.Target} {n.Html}"))));

    private static async Task<IPage> OpenAsync(IBrowserContext context, Guid id)
    {
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{id}");
        await page.Locator(".zauber-ws-head input.zauber-name-input").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
        return page;
    }

    private static async Task ShowInfoAsync(IPage page)
    {
        await page.Locator(".zauber-viewbar").GetByRole(AriaRole.Radio, new() { Name = "Info" }).ClickAsync();
        await page.Locator($"{Info}:visible").WaitForAsync();
        await page.Locator($"{History} .zauber-history").WaitForAsync();
    }

    // A row's "…": pressed while its menu shows, the menu named by it
    private static async Task OpenRowMenuAsync(IPage page, ILocator row, string label)
    {
        var button = row.GetByRole(AriaRole.Button, new() { Name = label });
        await button.ClickAsync();
        await Assertions.Expect(button).ToHaveAttributeAsync("aria-expanded", "true");
        await Assertions.Expect(page.Locator(".is-row-menu")).ToBeVisibleAsync();
        // Radzen's popup has faded in (axe reads colours through its opacity)
        await page.WaitForFunctionAsync(
            "() => { const p = document.querySelector('.is-row-menu')?.closest('.rz-popup'); return !!p && getComputedStyle(p).opacity === '1'; }");
    }

    private static ILocator Heading(IPage page) =>
        page.Locator(".zauber-ws-scroll [role=tabpanel]:visible input.rz-textbox").First;

    private static string? Value(ContentItem content, string alias) =>
        content.PropertyData.FirstOrDefault(p => p.Alias == alias)?.Value;

    private Task<SeoRedirect> SaveRedirectAsync(SeoRedirect redirect) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var result = await sp.GetRequiredService<ISeoService>().SaveRedirectAsync(new SaveRedirectParameters { Redirect = redirect });
            return result.Entity ?? throw new InvalidOperationException("The redirect was not saved");
        });

    private Task<List<SeoRedirect>> RedirectsToAsync(Guid contentId) =>
        site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<ISeoService>().QueryRedirectsAsync(
            new QueryRedirectsParameters { ContentId = contentId, Cached = false }));

    private Task DeleteRedirectAsync(Guid id) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            await sp.GetRequiredService<ISeoService>().DeleteRedirectAsync(new DeleteRedirectParameters { Id = id });
            return true;
        });

    // The Content page type's views (its Templates); gives back the ones it had, to put back
    private Task<List<string>> SetPageTypeViewsAsync(List<string> views) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var contentService = sp.GetRequiredService<IContentService>();
            var type = await contentService.GetContentTypeAsync(new GetContentTypeParameters { Id = site.Data.ContentPageTypeId });
            var before = type!.AvailableContentViews.ToList();
            type.AvailableContentViews = views;
            var result = await contentService.SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = type });
            if (!result.Success)
            {
                throw new InvalidOperationException(string.Join("; ", result.Messages.Select(m => m.Message)));
            }

            return before;
        });
}
