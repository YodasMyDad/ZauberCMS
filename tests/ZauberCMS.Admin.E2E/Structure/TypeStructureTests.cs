using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.RecycleBin;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Components.Editors;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Admin.E2E.Structure;

/// <summary>
/// The type page's Structure and Settings views (UI redesign R5.6; guide §7.10; mock-ups types/t05, t07-a, t07-b; T1,
/// T7, RV-403), end to end: the allowed child types chosen as chips decide what Create offers under a page of the type;
/// a composition that would clash with the type's properties or a chosen composition's can't be ticked, and says why.
/// Each test makes its own types and pages and deletes them, so the class runs with the tests that change the sample
/// data (TreeDataChangesCollection).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class TypeStructureTests(AdminSite site)
{
    private const string Head = ".zauber-ws-head";

    [Fact]
    public async Task Allowed_children_limit_create_menu()
    {
        var suffix = Suffix();
        var parent = await SaveTypeAsync(TypeWith($"Kids parent {suffix}", $"kidsParent{suffix}"));
        await site.Data.AllowUnderLegalAsync(parent.Id);
        var item = await SavePageAsync(parent, $"Kids page {suffix}");
        var articleList = await TypeByAliasAsync("articleList");
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenTypeAsync(page, parent.Id);
            await View(page, "Structure").ClickAsync();

            // The card says what it is for; each switch has its On or Off beside it (T7)
            var card = page.Locator(".zauber-ws-inner .zauber-tabcard");
            await Assertions.Expect(card.Locator(".zauber-box-head p")).ToHaveTextAsync("Where this type can be created, and what can go under it");
            var root = card.Locator(".zauber-type-switch").First;
            await Assertions.Expect(root).ToHaveTextAsync("Off");
            await root.Locator(".rz-switch").ClickAsync();
            await Assertions.Expect(root).ToHaveTextAsync("On");
            await root.Locator(".rz-switch").ClickAsync();
            await Assertions.Expect(root).ToHaveTextAsync("Off");

            // Allowed child content types: a drop-down of chips (T1), empty at first (any type)
            var chips = card.Locator(".rz-dropdown.zauber-chips");
            await Assertions.Expect(chips).ToContainTextAsync("Add a content type");
            await chips.ClickAsync();
            await page.GetByRole(AriaRole.Option, new() { Name = "Article list", Exact = true }).ClickAsync();
            await page.GetByRole(AriaRole.Option, new() { Name = "Content page", Exact = true }).ClickAsync();
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(chips.Locator(".rz-chip")).ToHaveTextAsync([new System.Text.RegularExpressions.Regex("Article list"),
                new System.Text.RegularExpressions.Regex("Content page")]);
            await RecycleBinPageTests.AssertNoAxeViolationsAsync(page);

            await page.Locator("[data-zauber-save]").ClickAsync();
            await WaitForStoredAsync(parent.Id, t => t.AllowedChildContentTypes.Count == 2);
            var stored = (await GetTypeAsync(parent.Id))!;
            Assert.Equal(new[] { articleList.Id, site.Data.ContentPageTypeId }.Order(), stored.AllowedChildContentTypes.Order());

            // Create under a page of the type offers those two only
            var content = await context.NewPageAsync();
            await AdminPage.GotoAsync(content, "/admin/content");
            await SidebarTree.ExpandAsync(content, SidebarTree.Row(content, site.Data.HomeId));
            await SidebarTree.ExpandAsync(content, SidebarTree.Row(content, site.Data.LegalId));
            var row = SidebarTree.Row(content, item.Id);
            await row.WaitForAsync();
            await (await SidebarTree.ActionAsync(row, "create")).ClickAsync();
            var panel = await SidebarTree.PanelAsync(content);
            Assert.Equal(["Article list", "Content page"],
                (await panel.Locator(".zauber-choice-name").AllTextContentsAsync()).Select(t => t.Trim()).ToList());
            await SidebarTree.ClosePanelAsync(content);

            // One chip taken off and saved: one type allowed, so Create opens its editor at once
            await chips.Locator(".rz-chip").Filter(new() { HasText = "Content page" }).Locator("button").ClickAsync();
            await Assertions.Expect(chips.Locator(".rz-chip")).ToHaveCountAsync(1);
            await page.Locator("[data-zauber-save]").ClickAsync();
            await WaitForStoredAsync(parent.Id, t => t.AllowedChildContentTypes.Count == 1);
            await content.ReloadAsync();
            await AdminPage.WaitForShellAsync(content);
            await SidebarTree.ExpandAsync(content, SidebarTree.Row(content, site.Data.HomeId));
            await SidebarTree.ExpandAsync(content, SidebarTree.Row(content, site.Data.LegalId));
            row = SidebarTree.Row(content, item.Id);
            await (await SidebarTree.ActionAsync(row, "create")).ClickAsync();
            await AdminPage.WaitForUrlAsync(content, url => url.Contains($"contentType={articleList.Id}", StringComparison.OrdinalIgnoreCase),
                new PageWaitForURLOptions { WaitUntil = WaitUntilState.Commit });
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(item.Id);
            await DeleteTypesAsync(parent.Id);
        }
    }

    [Fact]
    public async Task Clashing_composition_is_disabled()
    {
        var suffix = Suffix();
        var clashing = await SaveTypeAsync(TypeWith($"Clash comp {suffix}", $"clashComp{suffix}", composition: true,
            properties: ("Subtitle", $"subtitle{suffix}")));
        var free = await SaveTypeAsync(TypeWith($"Free comp {suffix}", $"freeComp{suffix}", composition: true,
            properties: ("Teaser", $"teaser{suffix}")));
        var twin = await SaveTypeAsync(TypeWith($"Twin comp {suffix}", $"twinComp{suffix}", composition: true,
            properties: ("Teaser too", $"teaser{suffix}")));
        var type = await SaveTypeAsync(TypeWith($"Clash type {suffix}", $"clashType{suffix}",
            properties: ("Subtitle", $"subtitle{suffix}")));
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenTypeAsync(page, type.Id);
            await View(page, "Settings").ClickAsync();

            // The type has subtitle: the composition that has it too can't be ticked, and says why under its name
            var list = page.Locator(".rz-listbox[aria-labelledby=contentTypeCompositionsLabel]");
            var clashItem = Item(list, clashing.Name!);
            await Assertions.Expect(clashItem).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("rz-state-disabled"));
            await Assertions.Expect(clashItem.Locator(".zauber-type-choice-why")).ToHaveTextAsync(
                $"Can't be added: {type.Name} already has a property with the alias subtitle{suffix}.");
            // Said to a screen reader too: the option's name has why after it
            await Assertions.Expect(clashItem).ToHaveAttributeAsync("aria-label",
                $"{clashing.Name} Can't be added: {type.Name} already has a property with the alias subtitle{suffix}.");
            await Assertions.Expect(clashItem).ToHaveAttributeAsync("aria-disabled", "true");
            await clashItem.ClickAsync(new() { Force = true });
            await Assertions.Expect(clashItem).ToHaveAttributeAsync("aria-selected", "false");

            // The others can; one ticked, the one sharing its alias can't be any more
            await Assertions.Expect(Item(list, twin.Name!)).Not.ToHaveClassAsync(new System.Text.RegularExpressions.Regex("rz-state-disabled"));
            await Item(list, free.Name!).ClickAsync();
            await Assertions.Expect(Item(list, free.Name!)).ToHaveAttributeAsync("aria-selected", "true");
            await Assertions.Expect(Item(list, twin.Name!)).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("rz-state-disabled"));
            await Assertions.Expect(Item(list, twin.Name!).Locator(".zauber-type-choice-why")).ToHaveTextAsync(
                $"Can't be added: {free.Name} already has a property with the alias teaser{suffix}.");
            await RecycleBinPageTests.AssertNoAxeViolationsAsync(page);

            // Is element type has its Off beside it (T7)
            await Assertions.Expect(page.Locator(".zauber-ws-inner .zauber-type-switch")).ToHaveTextAsync("Off");

            // Saved with the one that fits; the free one's properties are on the page
            await page.Locator("[data-zauber-save]").ClickAsync();
            await WaitForStoredAsync(type.Id, t => t.CompositionIds.SequenceEqual([free.Id]));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypesAsync(type.Id, clashing.Id, free.Id, twin.Id);
        }
    }

    // ---- Axe (guide §9): the lane's screens at 1440 in light and dark and at 390 ----

    [Theory]
    [InlineData(1440, false)]
    [InlineData(1440, true)]
    [InlineData(390, false)]
    public async Task Structure_screens_have_no_axe_violation(int width, bool dark)
    {
        var suffix = Suffix();
        var shared = await SaveTypeAsync(TypeWith($"Axe comp {suffix}", $"axeComp{suffix}", composition: true,
            properties: ("Axe title", $"axeTitle{suffix}")));
        var clash = await SaveTypeAsync(TypeWith($"Axe clash {suffix}", $"axeClash{suffix}", composition: true,
            properties: ("Axe heading", $"axeHeading{suffix}")));
        var type = await SaveTypeAsync(TypeWith($"Axe type {suffix}", $"axeType{suffix}", properties: ("Axe heading", $"axeHeading{suffix}")));
        var user = await SaveTypeAsync(new ContentType { Name = $"Axe user {suffix}", Alias = $"axeUser{suffix}", CompositionIds = [shared.Id] });
        var folder = await SaveTypeAsync(new ContentType { Name = $"Axe folder {suffix}", Alias = $"axeFolder{suffix}", IsFolder = true, Icon = "folder" });
        try
        {
            await using var context = await site.NewContextAsync(width, 900, dark: dark);
            var page = await context.NewPageAsync();
            var found = new List<string>();
            async Task CheckAsync(string screen)
            {
                foreach (var violation in await AxeReport.RunAsync(page))
                {
                    found.Add($"{screen}: {violation.Rule} {string.Join(" | ", violation.Nodes.Select(n => n.Target))}");
                }
            }

            // t05, t07-a (a clashing composition off)
            await OpenTypeAsync(page, type.Id);
            await View(page, "Structure").ClickAsync();
            await page.Locator(".rz-dropdown.zauber-chips").WaitForAsync();
            await CheckAsync("structure");
            await View(page, "Settings").ClickAsync();
            await Assertions.Expect(page.Locator(".rz-multiselect-item.rz-state-disabled")).ToHaveCountAsync(1);
            await CheckAsync("settings");

            // t08-a, t08-b: a composition's Used by
            await OpenTypeAsync(page, shared.Id);
            await Assertions.Expect(page.Locator(".zauber-type-usedby-link")).ToBeVisibleAsync();
            await CheckAsync("composition design");
            await page.Locator(".zauber-type-usedby-link").ClickAsync();
            await Assertions.Expect(page.Locator(".zauber-type-usedby li")).ToHaveCountAsync(1);
            await CheckAsync("composition settings");

            // t30-d: the Create folder panel; t30-a: a new type
            await AdminPage.GotoAsync(page, "/admin/structure");
            if (await AdminPage.IsNarrowAsync(page))
            {
                await AdminPage.OpenSidebarAsync(page);
            }

            var row = SidebarTree.Row(page, folder.Name!);
            await row.WaitForAsync();
            await (await SidebarTree.ActionAsync(row, "more")).ClickAsync();
            await SidebarTree.ChooseAsync(page, "Create folder…");
            await SidebarTree.PanelAsync(page);
            await page.WaitForFunctionAsync("() => !document.getAnimations().some(a => a.playState === 'running')");
            await CheckAsync("create folder");
            await AdminPage.GotoAsync(page, "/admin/structure/createcomposition");
            await page.Locator($"{Head} input.zauber-name-input").WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
            await CheckAsync("new composition");

            Assert.True(found.Count == 0, string.Join(Environment.NewLine, found));
        }
        finally
        {
            await DeleteTypesAsync(user.Id, type.Id, shared.Id, clash.Id, folder.Id);
        }
    }

    // ---- Keyboard (guide §14.2): the lane's flows work from the keyboard alone ----

    [Fact]
    public async Task Structure_flows_by_keyboard()
    {
        var suffix = Suffix();
        var shared = await SaveTypeAsync(TypeWith($"Keys comp {suffix}", $"keysComp{suffix}", composition: true,
            properties: ("Keys title", $"keysTitle{suffix}")));
        var type = await SaveTypeAsync(TypeWith($"Keys type {suffix}", $"keysType{suffix}"));
        var user = await SaveTypeAsync(new ContentType { Name = $"Keys user {suffix}", Alias = $"keysUser{suffix}", CompositionIds = [shared.Id] });
        Guid? folder = null;
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenTypeAsync(page, type.Id);

            // Structure: the views by arrow keys; a switch by Space; a child type chosen in the chips by the keys
            await View(page, "Design").FocusAsync();
            await page.Keyboard.PressAsync("ArrowRight");
            await page.Keyboard.PressAsync("Enter");
            var card = page.Locator(".zauber-ws-inner .zauber-tabcard");
            await Assertions.Expect(card.Locator(".zauber-box-head h2")).ToHaveTextAsync("Structure");
            var root = card.Locator(".zauber-type-switch").First;
            await root.Locator("input[role=switch]").FocusAsync();
            await page.Keyboard.PressAsync("Space");
            await Assertions.Expect(root).ToHaveTextAsync("On");
            var chips = card.Locator(".rz-dropdown.zauber-chips");
            await chips.FocusAsync();
            await page.Keyboard.PressAsync("Alt+ArrowDown");
            var option = page.GetByRole(AriaRole.Option, new() { Name = "Article", Exact = true });
            await Assertions.Expect(option).ToBeVisibleAsync();
            for (var i = 0; i < 20 && await option.GetAttributeAsync("class") is { } css && !css.Contains("rz-state-focused"); i++)
            {
                await page.Keyboard.PressAsync("ArrowDown");
            }

            await page.Keyboard.PressAsync("Enter");
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(chips.Locator(".rz-chip")).ToHaveCountAsync(1);
            await page.Keyboard.PressAsync("Control+s");
            await WaitForStoredAsync(type.Id, t => t.AllowAtRoot && t.AllowedChildContentTypes.Count == 1);

            // A composition's Used by from the keyboard: the header's button shows the list, its heading focused
            await OpenTypeAsync(page, shared.Id);
            var usedBy = page.Locator(".zauber-type-usedby-link");
            await usedBy.FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator("#typeUsedByHeading")).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(page.GetByRole(AriaRole.Link, new() { Name = user.Name!, Exact = true })).ToBeFocusedAsync();

            // Create folder from a caption's "+" by the keys: the menu, the panel, Enter creates
            await AdminPage.GotoAsync(page, "/admin/structure");
            var plus = page.Locator(".rz-sidebar button[aria-label=\"Create in Compositions\"]");
            await plus.FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            var menu = SidebarTree.Menu(page);
            await Assertions.Expect(menu).ToBeVisibleAsync();
            await page.WaitForFunctionAsync("() => !!document.activeElement?.closest('.rz-context-menu')");
            // The arrow key moves the menu's highlight (Radzen's focused item) from Create composition… to Create folder…
            await page.Keyboard.PressAsync("ArrowDown");
            await Assertions.Expect(menu.Locator(".rz-navigation-item").Filter(new() { HasText = "Create folder…" }))
                .ToHaveClassAsync(new System.Text.RegularExpressions.Regex("rz-state-focused"));

            await page.Keyboard.PressAsync("Enter");
            var panel = await SidebarTree.PanelAsync(page);
            await Assertions.Expect(panel.Locator("input[name=createTypeFolderName]")).ToBeFocusedAsync();
            await page.Keyboard.TypeAsync($"Keys folder {suffix}");
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
            folder = (await site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<IContentService>()
                .QueryContentTypesAsync(new QueryContentTypesParameters
                {
                    IncludeFolders = true, IncludeCompositions = true, WhereClause = x => x.Name == $"Keys folder {suffix}"
                })).Items.SingleOrDefault()))?.Id;
            Assert.NotNull(folder);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            if (folder is { } id)
            {
                await DeleteTypesAsync(id);
            }

            await DeleteTypesAsync(user.Id, type.Id, shared.Id);
        }
    }

    // ---- helpers ----

    private static ILocator View(IPage page, string name) =>
        page.Locator($"{Head} .zauber-viewbar [role=radio]").Filter(new() { HasText = name });

    // A composition's option, named by its name (and why it can't be ticked, after it)
    private static ILocator Item(ILocator list, string name) =>
        list.Locator($"li.rz-multiselect-item[aria-label^=\"{name}\"]");

    private static async Task OpenTypeAsync(IPage page, Guid id)
    {
        await AdminPage.GotoAsync(page, $"/admin/structure/updatecontentype/{id}");
        await page.Locator($"{Head} input.zauber-name-input").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
    }

    private static string Suffix() => Guid.NewGuid().ToString("N")[..6];

    // A type with one "Content" tab and the given text box properties
    private static ContentType TypeWith(string name, string alias, bool composition = false,
        params (string Name, string Alias)[] properties)
    {
        var tab = new Tab { Name = "Content", SortOrder = 1, IsCompositionTab = composition };
        var type = new ContentType { Name = name, Alias = alias, Icon = "article", IsComposition = composition };
        type.Tabs.Add(tab);
        var editor = new TextProperty();
        var sort = 1;
        foreach (var (propertyName, propertyAlias) in properties)
        {
            type.ContentProperties.Add(new PropertyType
            {
                Name = propertyName, Alias = propertyAlias, Component = editor.GetType().FullName,
                ComponentAlias = editor.Alias, TabId = tab.Id, TabAlias = tab.Alias, SortOrder = sort++,
                IsFromComposition = composition
            });
        }

        return type;
    }

    private Task<ContentType> SaveTypeAsync(ContentType type) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var saved = await sp.GetRequiredService<IContentService>().SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = type });
            return saved.Success && saved.Entity != null
                ? saved.Entity
                : throw new InvalidOperationException($"Type {type.Name}: {string.Join("; ", saved.Messages.Select(m => m.Message))}");
        });

    private Task<ContentType?> GetTypeAsync(Guid id) =>
        site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IContentService>().GetContentTypeAsync(new GetContentTypeParameters { Id = id }));

    private Task<ContentType> TypeByAliasAsync(string alias) =>
        site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<IContentService>()
            .QueryContentTypesAsync(new QueryContentTypesParameters { WhereClause = x => x.Alias == alias })).Items.Single());

    private Task<ContentItem> SavePageAsync(ContentType type, string name) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var saved = await sp.GetRequiredService<IContentService>().SaveContentAsync(new SaveContentParameters
            {
                Content = new ContentItem
                {
                    Name = name, ContentTypeId = type.Id, ContentTypeAlias = type.Alias, ParentId = site.Data.LegalId,
                    Published = true
                }
            });
            return saved.Success && saved.Entity != null
                ? saved.Entity
                : throw new InvalidOperationException($"Page {name}: {string.Join("; ", saved.Messages.Select(m => m.Message))}");
        });

    // A save is a round trip: read the stored type until it is as expected, for 10 s at most
    private async Task WaitForStoredAsync(Guid id, Func<ContentType, bool> done)
    {
        for (var tries = 0; tries < 100; tries++)
        {
            if (await GetTypeAsync(id) is { } stored && done(stored))
            {
                return;
            }

            await Task.Delay(100);
        }

        Assert.Fail("The type was not saved as expected");
    }

    // In the order given (what uses a type first); a type already gone is skipped
    private async Task DeleteTypesAsync(params Guid[] ids)
    {
        foreach (var id in ids)
        {
            await site.Data.AsAdministratorAsync(async sp =>
            {
                await sp.GetRequiredService<IContentService>().DeleteContentTypeAsync(new DeleteContentTypeParameters { ContentTypeId = id });
                return true;
            });
        }
    }
}
