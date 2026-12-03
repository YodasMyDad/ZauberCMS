using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.RecycleBin;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Admin.E2E.Structure;

/// <summary>
/// The Structure section's type flows (UI redesign R5.13, R5.16, R5.18; mock-ups <c>types/t11-a</c>, <c>t11-b</c>,
/// <c>t31-a</c>, <c>t32-a</c>…<c>t32-d</c>, <c>t36-a</c>…<c>t36-g</c>, <c>shell/b03-a</c>; RV-39), end to end from the
/// trees: Move lists folders only and moves when Move is pressed; a delete that something holds back is refused before
/// any red confirm, saying what holds it back, with Close only; Export downloads the type's file at once and Import…
/// takes it back. Each test makes its own types, folders and pages and deletes them, so they run with the tests that
/// change the sample data (TreeDataChangesCollection).
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public partial class TypeFlowsTests(AdminSite site)
{
    private static ILocator Dialog(IPage page) => page.Locator(".rz-dialog.zauber-dlg");

    // ---- R5.16: Move (t31-a) ----

    [Fact]
    public async Task Move_type_to_folder()
    {
        var suffix = Suffix();
        var folder = await SaveTypeAsync(new ContentType { Name = $"Flow folder {suffix}", Alias = $"flowFolder{suffix}", IsFolder = true, Icon = "folder" });
        var inner = await SaveTypeAsync(new ContentType { Name = $"Flow inner {suffix}", Alias = $"flowInner{suffix}", IsFolder = true, Icon = "folder", ParentId = folder.Id });
        var type = await SaveTypeAsync(new ContentType { Name = $"Flow type {suffix}", Alias = $"flowType{suffix}" });
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/structure");
            await OpenMenuAsync(page, type.Name!);
            Assert.Equal(["Copy…", "Move…", "Export", "Delete"], await SidebarTree.MenuItemsAsync(page));
            await SidebarTree.ChooseAsync(page, "Move…");

            // The panel: the verb with the type under it, the lede, why only folders are listed, The top level first,
            // then the folders (no types), a status line, and Move unavailable until a place is chosen
            var panel = await SidebarTree.PanelAsync(page);
            await Assertions.Expect(panel.Locator("h2")).ToContainTextAsync("Move");
            await Assertions.Expect(panel.Locator(".zauber-flow-lede")).ToHaveTextAsync($"Choose where to move {type.Name} to in the tree structure below.");
            await Assertions.Expect(panel.Locator(".zauber-flow-offhelp")).ToHaveTextAsync("Only folders are listed: a type goes at the top level or in a folder.");
            await Assertions.Expect(panel.Locator(".zauber-place-top")).ToContainTextAsync("The top level");
            var tree = panel.GetByRole(AriaRole.Tree, new() { Name = $"Choose where to move {type.Name}" });
            await Assertions.Expect(tree.Locator($".zauber-tree-name[title=\"{folder.Name}\"]")).ToHaveCountAsync(1);
            await Assertions.Expect(tree.Locator(".zauber-tree-name[title=\"Content page\"]")).ToHaveCountAsync(0);
            await Assertions.Expect(panel.Locator(".zauber-flow-status")).ToHaveTextAsync($"Choose where {type.Name} goes.");
            var move = panel.GetByRole(AriaRole.Button, new() { Name = "Move", Exact = true });
            await Assertions.Expect(move).ToBeDisabledAsync();
            await AxeAsync(page);

            // A folder chosen: the status says where it goes; nothing moves yet
            await tree.Locator($".zauber-tree-name[title=\"{folder.Name}\"]").ClickAsync();
            await Assertions.Expect(panel.Locator(".zauber-flow-status")).ToHaveTextAsync($"{type.Name} will be moved into {folder.Name}.");
            Assert.Null((await GetTypeAsync(type.Id))!.ParentId);
            await move.ClickAsync();

            // Moved, said, and the panel gone
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast")).ToContainTextAsync($"'{type.Name}' moved");
            Assert.Equal(folder.Id, (await GetTypeAsync(type.Id))!.ParentId);

            // A folder can't go in itself or a folder under it: both greyed out, and choosing one does nothing
            await OpenMenuAsync(page, folder.Name!);
            await SidebarTree.ChooseAsync(page, "Move…");
            panel = await SidebarTree.PanelAsync(page);
            tree = panel.GetByRole(AriaRole.Tree);
            var own = tree.Locator(".rz-treenode-content").Filter(new() { Has = page.Locator($".zauber-tree-name[title=\"{folder.Name}\"]") });
            await Assertions.Expect(own).ToHaveAttributeAsync("aria-disabled", "true");
            await SidebarTree.ExpandAsync(page, own);
            var under = tree.Locator(".rz-treenode-content").Filter(new() { Has = page.Locator($".zauber-tree-name[title=\"{inner.Name}\"]") });
            await Assertions.Expect(under).ToHaveAttributeAsync("aria-disabled", "true");
            await under.Locator(".zauber-tree-name").ClickAsync();
            await Assertions.Expect(panel.Locator(".zauber-flow-status")).ToHaveTextAsync($"Choose where {folder.Name} goes.");
            await Assertions.Expect(panel.GetByRole(AriaRole.Button, new() { Name = "Move", Exact = true })).ToBeDisabledAsync();

            // The top level is always a place
            await panel.Locator(".zauber-place-top").ClickAsync();
            await Assertions.Expect(panel.Locator(".zauber-flow-status")).ToHaveTextAsync($"{folder.Name} will be moved to the top level.");
            await SidebarTree.ClosePanelAsync(page);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypesAsync(type.Id, inner.Id, folder.Id);
        }
    }

    // ---- R5.16: refusals before any red confirm (t32-a, t32-b, t32-c) ----

    [Fact]
    public async Task Delete_type_in_use_explains_and_keeps_it()
    {
        var suffix = Suffix();
        var type = await SaveTypeAsync(new ContentType { Name = $"Flow used {suffix}", Alias = $"flowUsed{suffix}", Icon = "article" });
        await site.Data.AllowUnderLegalAsync(type.Id);
        var kept = await SavePageAsync(type, $"Flow page {suffix}");
        var binned = await SavePageAsync(type, $"Flow binned {suffix}");
        var folder = await SaveTypeAsync(new ContentType { Name = $"Flow full {suffix}", Alias = $"flowFull{suffix}", IsFolder = true, Icon = "folder" });
        var inFolder = await SaveTypeAsync(new ContentType { Name = $"Flow in folder {suffix}", Alias = $"flowInFolder{suffix}", ParentId = folder.Id, Icon = "web" });
        try
        {
            await site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IContentService>().DeleteContentAsync(
                new DeleteContentParameters { ContentId = binned.Id, MoveToRecycleBin = true }));
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/structure");

            // A type with pages (t32-a): why, what to do, Close only and focused; no red, nothing deleted
            await OpenMenuAsync(page, type.Name!);
            await SidebarTree.ChooseAsync(page, "Delete");
            var dialog = Dialog(page);
            await Assertions.Expect(dialog.Locator("h2")).ToHaveTextAsync($"{type.Name} can't be deleted yet");
            await Assertions.Expect(dialog.Locator(".zauber-dlg-text").First).ToHaveTextAsync($"{type.Name} is used by 2 pages. One of them is in the recycle bin.");
            await Assertions.Expect(dialog.Locator(".zauber-dlg-text b")).ToHaveTextAsync(type.Name!);
            await Assertions.Expect(dialog.Locator(".zauber-dlg-text").Nth(1)).ToHaveTextAsync(
                $"Delete those pages, and delete them from the recycle bin too, before you delete {type.Name}.");
            await AssertCloseOnlyAsync(dialog);
            await AxeAsync(page);
            await dialog.Locator(".zauber-dlg-btns button").ClickAsync();
            await Assertions.Expect(Dialog(page)).ToHaveCountAsync(0);
            Assert.NotNull(await GetTypeAsync(type.Id));
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast")).ToHaveCountAsync(0);

            // A folder with types (t32-b): its types as links, each with its kind
            await OpenMenuAsync(page, folder.Name!);
            await SidebarTree.ChooseAsync(page, "Delete");
            dialog = Dialog(page);
            await Assertions.Expect(dialog.Locator("h2")).ToHaveTextAsync($"{folder.Name} can't be deleted yet");
            await Assertions.Expect(dialog.Locator(".zauber-dlg-text")).ToHaveTextAsync(
                $"{folder.Name} isn't empty. Move the types in it somewhere else, or delete them, first.");
            var rows = dialog.GetByRole(AriaRole.List, new() { Name = $"Types in {folder.Name}" }).Locator("li");
            await Assertions.Expect(rows).ToHaveCountAsync(1);
            await Assertions.Expect(rows.Locator("a")).ToHaveTextAsync(inFolder.Name!);
            await Assertions.Expect(rows.Locator("a")).ToHaveAttributeAsync("href", $"/admin/structure/updatecontentype/{inFolder.Id}");
            await Assertions.Expect(rows.Locator(".zauber-dlg-ref-meta")).ToHaveTextAsync("Content type");
            await AssertCloseOnlyAsync(dialog);
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(Dialog(page)).ToHaveCountAsync(0);
            Assert.NotNull(await GetTypeAsync(folder.Id));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(kept.Id);
            await site.Data.DeletePageAsync(binned.Id);
            await DeleteTypesAsync(type.Id, inFolder.Id, folder.Id);
        }
    }

    [Fact]
    public async Task Delete_element_type_in_use_names_pages()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/structure");

        // The sample's Feature block is on Home and Features (t32-c): each page a link with its address and its state
        await OpenMenuAsync(page, "Feature block");
        await SidebarTree.ChooseAsync(page, "Delete");
        var dialog = Dialog(page);
        await Assertions.Expect(dialog.Locator("h2")).ToHaveTextAsync("Feature block can't be deleted yet");
        await Assertions.Expect(dialog.Locator(".zauber-dlg-text")).ToHaveTextAsync(
            "Blocks of Feature block are on 2 pages. Remove those blocks first; a page in the recycle bin is deleted from there.");
        var rows = dialog.GetByRole(AriaRole.List, new() { Name = "Pages with Feature block blocks" }).Locator("li");
        await Assertions.Expect(rows.Locator("a")).ToHaveTextAsync(["Features", "Home"]);
        await Assertions.Expect(rows.Nth(0).Locator("a")).ToHaveAttributeAsync("href", $"/admin/content/updatecontent/{site.Data.FeaturesId}");
        await Assertions.Expect(rows.Nth(0).Locator(".zauber-dlg-ref-meta")).ToHaveTextAsync("/features");
        await Assertions.Expect(rows.Locator(".zauber-status-badge")).ToHaveTextAsync(["Published", "Published"]);
        // No page holds one in its draft only: no line on what Draft means
        await Assertions.Expect(dialog.Locator(".zauber-dlg-note")).ToHaveCountAsync(0);
        await AssertCloseOnlyAsync(dialog);
        await AxeAsync(page);

        // At 390 the alert is a sheet at the bottom, its rows cut with an ellipsis, Close 44px across it (t32-d)
        await page.SetViewportSizeAsync(390, 844);
        var close = dialog.Locator(".zauber-dlg-btns button");
        var box = (await close.BoundingBoxAsync())!;
        Assert.True(box.Height >= 44, $"Close is {box.Height}px high");
        await AxeAsync(page);
        await close.ClickAsync();
        await Assertions.Expect(Dialog(page)).ToHaveCountAsync(0);
        await AdminPage.AssertNoErrorAsync(page);
    }

    // ---- R5.13: compositions (t11-a, t11-b) ----

    [Fact]
    public async Task Delete_composition_in_use_names_its_types_and_keeps_it()
    {
        var suffix = Suffix();
        var used = await SaveTypeAsync(new ContentType { Name = $"Flow shared {suffix}", Alias = $"flowShared{suffix}", IsComposition = true, Icon = "link" });
        var unused = await SaveTypeAsync(new ContentType { Name = $"Flow spare {suffix}", Alias = $"flowSpare{suffix}", IsComposition = true, Icon = "link" });
        var news = await SaveTypeAsync(new ContentType { Name = $"Flow news {suffix}", Alias = $"flowNews{suffix}", CompositionIds = [used.Id], Icon = "newspaper" });
        var card = await SaveTypeAsync(new ContentType { Name = $"Flow card {suffix}", Alias = $"flowCard{suffix}", IsElementType = true, CompositionIds = [used.Id], Icon = "style" });
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/structure");

            // In use (t11-a): the types that use it, each a link with its kind; Close only; it stays
            await OpenMenuAsync(page, used.Name!);
            await SidebarTree.ChooseAsync(page, "Delete");
            var dialog = Dialog(page);
            await Assertions.Expect(dialog.Locator("h2")).ToHaveTextAsync($"{used.Name} can't be deleted yet");
            await Assertions.Expect(dialog.Locator(".zauber-dlg-text")).ToHaveTextAsync(
                $"{used.Name} is used by 2 content types. Remove it from their Compositions (Settings view) first, then delete it.");
            var rows = dialog.GetByRole(AriaRole.List, new() { Name = $"Types that use {used.Name}" }).Locator("li");
            await Assertions.Expect(rows.Locator("a")).ToHaveTextAsync([card.Name!, news.Name!]);
            await Assertions.Expect(rows.Locator(".zauber-dlg-ref-meta")).ToHaveTextAsync(["Element type", "Content type"]);
            await AssertCloseOnlyAsync(dialog);
            await AxeAsync(page);
            await dialog.Locator(".zauber-dlg-btns button").ClickAsync();
            await Assertions.Expect(Dialog(page)).ToHaveCountAsync(0);
            Assert.NotNull(await GetTypeAsync(used.Id));

            // Unused (t11-b): the red confirm, saying no type uses it; Cancel first and focused
            await OpenMenuAsync(page, unused.Name!);
            await SidebarTree.ChooseAsync(page, "Delete");
            dialog = Dialog(page);
            await Assertions.Expect(dialog.Locator("h2")).ToHaveTextAsync($"Delete {unused.Name}?");
            await Assertions.Expect(dialog.Locator(".zauber-dlg-text")).ToHaveTextAsync($"Delete the content type {unused.Name}? This cannot be undone.");
            await Assertions.Expect(dialog.Locator(".zauber-dlg-note")).ToHaveTextAsync("No content types use it.");
            var buttons = dialog.Locator(".zauber-dlg-btns button");
            await Assertions.Expect(buttons).ToHaveTextAsync(["Cancel", "Delete"]);
            await Assertions.Expect(buttons.First).ToBeFocusedAsync();
            Assert.Contains("rz-danger", await buttons.Last.GetAttributeAsync("class") ?? "");
            await AxeAsync(page);
            await buttons.Last.ClickAsync();
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast")).ToContainTextAsync($"'{unused.Name}' deleted");
            Assert.Null(await GetTypeAsync(unused.Id));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypesAsync(news.Id, card.Id, used.Id, unused.Id);
        }
    }

    // ---- R5.18: Export and Import (t36-a…t36-g) ----

    [Fact]
    public async Task Export_then_import_into_fresh_site()
    {
        var suffix = Suffix();
        var tab = new Tab { Name = "Content", SortOrder = 1 };
        var type = await SaveTypeAsync(new ContentType
        {
            Name = $"Flow event {suffix}", Alias = $"flowEvent{suffix}", Icon = "event", Tabs = [tab, .. new ContentType().Tabs],
            ContentProperties =
            [
                new PropertyType
                {
                    Name = "Starts", Alias = "starts", Component = typeof(ZauberCMS.Components.Editors.TextProperty).FullName,
                    ComponentAlias = "ZauberCMS.Textbox", TabId = tab.Id, TabAlias = tab.Alias, SortOrder = 1
                }
            ]
        });
        Guid? imported = null;
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/structure");

            // Export on the type's "…": the file at once, no dialog and no toast (t36-a)
            await OpenMenuAsync(page, type.Name!);
            var download = await page.RunAndWaitForDownloadAsync(() => SidebarTree.ChooseAsync(page, "Export"));
            Assert.Equal($"{type.Alias}.json", download.SuggestedFilename);
            var file = Path.Combine(site.Root, $"export-{suffix}.json");
            await download.SaveAsAsync(file);
            var package = ContentTypePackage.Read(await File.ReadAllTextAsync(file, TestContext.Current.CancellationToken))!;
            Assert.Equal(type.Alias, package.Type.Alias);
            Assert.Equal(["starts"], package.Type.ContentProperties.Select(p => p.Alias));
            await Assertions.Expect(Dialog(page)).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast")).ToHaveCountAsync(0);

            // The site without it, as a site the file goes to
            await DeleteTypesAsync(type.Id);
            await AdminPage.GotoAsync(page, "/admin/structure");

            // Import… on the caption's "…", after a separator (t36-b); the panel with nothing chosen (t36-c)
            await page.Locator(".rz-sidebar button[aria-label=\"Actions for Content types\"]").ClickAsync();
            Assert.Equal(["Create content type…", "Create folder…", "Import…"], await SidebarTree.MenuItemsAsync(page));
            await SidebarTree.ChooseAsync(page, "Import…");
            var panel = await SidebarTree.PanelAsync(page);
            await Assertions.Expect(panel.Locator("h2")).ToContainTextAsync("Import");
            await Assertions.Expect(panel).ToContainTextAsync("Content types");
            var import = panel.GetByRole(AriaRole.Button, new() { Name = "Import", Exact = true });
            await Assertions.Expect(import).ToBeDisabledAsync();
            await Assertions.Expect(import).ToHaveAttributeAsync("title", "Choose a file first");
            var input = panel.Locator("input[type=file]");
            await Assertions.Expect(input).ToHaveAttributeAsync("accept", ".json");
            await AxeAsync(page);

            // The file read at once: its card (t36-d), Import available
            await input.SetInputFilesAsync(file);
            var card = panel.Locator(".zauber-picked");
            await Assertions.Expect(card.Locator(".zauber-picked-name")).ToHaveTextAsync(type.Name!);
            await Assertions.Expect(card.Locator(".zauber-picked-meta")).ToHaveTextAsync($"{type.Alias} · Content type · export-{suffix}.json");
            await Assertions.Expect(import).ToBeEnabledAsync();
            await AxeAsync(page);
            await import.ClickAsync();

            // Nothing missing: the panel closes and says so; the tree shows it
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast")).ToContainTextAsync($"'{type.Name}' imported");
            await SidebarTree.Row(page, type.Name!).WaitForAsync();
            var stored = await site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<IContentService>()
                .QueryContentTypesAsync(new QueryContentTypesParameters { WhereClause = x => x.Alias == type.Alias })).Items.Single());
            imported = stored.Id;
            Assert.Equal(type.Name, stored.Name);
            Assert.Equal(["starts"], stored.ContentProperties.Select(p => p.Alias));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypesAsync(type.Id);
            if (imported is { } id)
            {
                await DeleteTypesAsync(id);
            }
        }
    }

    [Fact]
    public async Task Import_with_existing_alias_is_refused()
    {
        var suffix = Suffix();
        var type = await SaveTypeAsync(new ContentType { Name = $"Flow article {suffix}", Alias = $"flowArticle{suffix}", Icon = "article" });
        try
        {
            var json = await site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IContentService>().ExportContentTypeAsync(type.Alias!));
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/structure");
            var panel = await OpenImportAsync(page, "Element types");
            await panel.Locator("input[type=file]").SetInputFilesAsync(new FilePayload
            {
                Name = $"{type.Alias}.json", MimeType = "application/json", Buffer = System.Text.Encoding.UTF8.GetBytes(json!)
            });
            var import = panel.GetByRole(AriaRole.Button, new() { Name = "Import", Exact = true });
            await import.ClickAsync();

            // Not imported (t36-e): the type that has the alias, as a link, and where it is; the file stays, Import too
            var alert = panel.Locator(".zauber-alert-error");
            await Assertions.Expect(alert.Locator(".zauber-alert-title")).ToHaveTextAsync("Not imported");
            await Assertions.Expect(alert.Locator(".zauber-alert-text")).ToHaveTextAsync(
                $"Another type on this site already has the alias {type.Alias}: {type.Name}, in Content types. Delete it, or change its alias, then import again.");
            await Assertions.Expect(alert.Locator("code")).ToHaveTextAsync(type.Alias!);
            await Assertions.Expect(alert.Locator("a")).ToHaveAttributeAsync("href", $"/admin/structure/updatecontentype/{type.Id}");
            await Assertions.Expect(panel.Locator(".zauber-picked")).ToHaveCountAsync(1);
            await Assertions.Expect(import).ToBeEnabledAsync();
            await AxeAsync(page);

            // Remove: the drop zone again, the chooser focused, Import unavailable
            await panel.GetByRole(AriaRole.Button, new() { Name = $"Remove {type.Alias}.json" }).ClickAsync();
            await Assertions.Expect(panel.Locator("input[type=file]")).ToBeFocusedAsync();
            await Assertions.Expect(import).ToBeDisabledAsync();

            // A file that isn't a type's export is said at once, before Import (ZA-1150)
            await panel.Locator("input[type=file]").SetInputFilesAsync(new FilePayload
            {
                Name = "notes.json", MimeType = "application/json", Buffer = "not json at all"u8.ToArray()
            });
            await Assertions.Expect(panel.Locator(".zauber-alert-error .zauber-alert-text")).ToHaveTextAsync("This file isn't a type exported from ZauberCMS.");
            await Assertions.Expect(import).ToBeDisabledAsync();
            await SidebarTree.ClosePanelAsync(page);
            Assert.Equal(type.Name, (await GetTypeAsync(type.Id))!.Name);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypesAsync(type.Id);
        }
    }

    [Fact]
    public async Task Import_reports_missing_composition()
    {
        var suffix = Suffix();
        var package = new ContentTypePackage
        {
            Type = new ContentTypeExport
            {
                Name = $"Flow imported {suffix}", Alias = $"flowImported{suffix}", Icon = "event", AllowAtRoot = true,
                CompositionAliases = ["flowNoSuchComposition"], ParentAlias = "flowNoSuchFolder"
            }
        };
        Guid? imported = null;
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/structure");
            var panel = await OpenImportAsync(page, "Compositions");
            await panel.Locator("input[type=file]").SetInputFilesAsync(new FilePayload
            {
                Name = "event.json", MimeType = "application/json", Buffer = JsonSerializer.SerializeToUtf8Bytes(package)
            });
            await panel.GetByRole(AriaRole.Button, new() { Name = "Import", Exact = true }).ClickAsync();

            // Imported without what the site lacks (t36-f): the panel stays open with the report and Close only
            var report = panel.Locator(".zauber-alert-warning");
            await Assertions.Expect(report.Locator(".zauber-alert-title")).ToHaveTextAsync($"{package.Type.Name} was imported, without what this site doesn't have");
            await Assertions.Expect(report.Locator("li")).ToHaveTextAsync([
                $"The composition flowNoSuchComposition isn't on this site, so {package.Type.Name} doesn't use it.",
                $"The folder flowNoSuchFolder isn't on this site, so {package.Type.Name} is at the top level."
            ]);
            var close = panel.Locator(".zauber-footer-actions button");
            await Assertions.Expect(close).ToHaveTextAsync(["Close"]);
            await Assertions.Expect(close).ToBeFocusedAsync();
            await Assertions.Expect(panel.GetByRole(AriaRole.Button, new() { Name = $"Remove event.json" })).ToHaveCountAsync(0);
            await AxeAsync(page);

            // It is in the tree (Content types, as its file says) at the top level
            await SidebarTree.Row(page, package.Type.Name).WaitForAsync();
            var stored = await site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<IContentService>()
                .QueryContentTypesAsync(new QueryContentTypesParameters { WhereClause = x => x.Alias == package.Type.Alias })).Items.Single());
            imported = stored.Id;
            Assert.Null(stored.ParentId);
            Assert.Empty(stored.CompositionIds);
            await close.ClickAsync();
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            if (imported is { } id)
            {
                await DeleteTypesAsync(id);
            }
        }
    }

    // ---- R5.7: create, copy and folders (t30-a…t30-f) ----

    public static TheoryData<string, string, int> Kinds => new()
    {
        { "Content types", "Create content type…", 4 },
        { "Element types", "Create element type…", 2 },
        { "Compositions", "Create composition…", 2 }
    };

    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task Create_each_kind_and_add_a_property(string caption, string create, int views)
    {
        var suffix = Suffix();
        Guid? created = null;
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/structure");
            await page.Locator($".rz-sidebar button[aria-label=\"Create in {caption}\"]").ClickAsync();
            await SidebarTree.ChooseAsync(page, create);
            await page.Locator(NameBox).WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);

            // A new type opens with one "Content" tab in the empty tab state (t30-a…t30-c), its views, no Actions
            await Assertions.Expect(page.Locator(".zauber-ws-head [role=tab]")).ToHaveTextAsync(["Content"]);
            await Assertions.Expect(page.Locator(".zauber-ws-inner .zauber-empty")).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator(".zauber-ws-head .zauber-viewbar [role=radio]")).ToHaveCountAsync(views);
            await Assertions.Expect(page.Locator(".zauber-ws-head [data-zauber-actions]")).ToHaveCountAsync(0);
            var name = $"Made {caption} {suffix}";
            await page.Locator(NameBox).FillAsync(name);
            await Assertions.Expect(page.Locator(AliasText)).ToHaveTextAsync(Alias(name));

            // Add property works at once: no "add a tab first"
            await page.Locator(".zauber-ws-head .zauber-ws-tools").GetByRole(AriaRole.Button, new() { Name = "Add property", Exact = true }).ClickAsync();
            var panel = await SidebarTree.PanelAsync(page);
            await panel.GetByText("Text box", new() { Exact = true }).First.ClickAsync();
            var rows = page.Locator(".zauber-ws-inner .zauber-type-prop");
            await Assertions.Expect(rows).ToHaveCountAsync(1);
            await rows.Locator("input.zauber-type-prop-name").FillAsync("Title");
            await page.Locator("[data-zauber-save]").ClickAsync();
            await AdminPage.WaitForUrlAsync(page, url => url.Contains("/admin/structure/updatecontentype/", StringComparison.OrdinalIgnoreCase));
            created = Guid.Parse(page.Url[(page.Url.LastIndexOf('/') + 1)..]);

            var stored = (await GetTypeAsync(created.Value))!;
            Assert.Equal(Alias(name), stored.Alias);
            Assert.Equal(caption == "Element types", stored.IsElementType);
            Assert.Equal(caption == "Compositions", stored.IsComposition);
            var tab = Assert.Single(stored.Tabs, t => !t.IsSystemTab);
            Assert.Equal("Content", tab.Name);
            var property = Assert.Single(stored.ContentProperties);
            Assert.Equal(("Title", "title", tab.Alias), (property.Name, property.Alias, property.TabAlias));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            if (created is { } id)
            {
                await DeleteTypesAsync(id);
            }
        }
    }

    [Fact]
    public async Task Create_folder_from_panel()
    {
        var suffix = Suffix();
        var parent = await SaveTypeAsync(new ContentType { Name = $"Flow parent {suffix}", Alias = Alias($"Flow parent {suffix}"), IsFolder = true, Icon = "folder" });
        var made = new List<Guid>();
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/structure");

            // From the caption's "+" (t30-d): the panel says where it goes, the name box has the focus
            await page.Locator(".rz-sidebar button[aria-label=\"Create in Element types\"]").ClickAsync();
            await SidebarTree.ChooseAsync(page, "Create folder…");
            var panel = await SidebarTree.PanelAsync(page);
            await Assertions.Expect(panel.Locator("h2")).ToContainTextAsync("Create folder");
            await Assertions.Expect(panel.Locator(".zauber-panel-subtitle")).ToHaveTextAsync("in Element types");
            await Assertions.Expect(panel.Locator(".zauber-flow-lede")).ToHaveTextAsync("The new folder goes in Element types.");
            var nameBox = panel.Locator("input[name=createTypeFolderName]");
            await Assertions.Expect(nameBox).ToBeFocusedAsync();
            var buttons = panel.Locator(".zauber-footer-actions button");
            await Assertions.Expect(buttons).ToHaveCountAsync(2);
            await Assertions.Expect(buttons.First).ToHaveTextAsync("Cancel");
            await Assertions.Expect(buttons.Last).ToHaveAccessibleNameAsync("Create folder");
            await AxeAsync(page);

            // No name: the summary and the message under the box, no toast, nothing made
            await buttons.Last.ClickAsync();
            await Assertions.Expect(panel.Locator(".zauber-field-message")).ToContainTextAsync("You cannot leave the name empty");
            await Assertions.Expect(nameBox).ToHaveAttributeAsync("aria-invalid", "true");
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast")).ToHaveCountAsync(0);

            // Named, Enter creates it: the panel closes, says so, and the tree shows it
            await nameBox.FillAsync($"Flow made {suffix}");
            await nameBox.PressAsync("Enter");
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast")).ToContainTextAsync($"'Flow made {suffix}' created");
            await Assertions.Expect(SidebarTree.Row(page, $"Flow made {suffix}")).ToBeVisibleAsync();
            var top = await TypeByAliasAsync(Alias($"Flow made {suffix}"));
            made.Add(top.Id);
            Assert.True(top is { IsFolder: true, IsElementType: true, IsComposition: false, ParentId: null });

            // From a folder's "…": in that folder; a name another type's alias has gets a number
            await OpenMenuAsync(page, parent.Name!);
            await SidebarTree.ChooseAsync(page, "Create folder…");
            panel = await SidebarTree.PanelAsync(page);
            await Assertions.Expect(panel.Locator(".zauber-panel-subtitle")).ToHaveTextAsync($"in {parent.Name}");
            await panel.Locator("input[name=createTypeFolderName]").FillAsync(parent.Name!);
            await panel.Locator(".zauber-footer-actions button").Last.ClickAsync();
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
            var inner = await TypeByAliasAsync(parent.Alias + "2");
            made.Add(inner.Id);
            Assert.True(inner is { IsFolder: true, IsElementType: false });
            Assert.Equal(parent.Id, inner.ParentId);
            // Its parent opened in the tree, so it shows
            await Assertions.Expect(page.Locator($".rz-sidebar .zauber-tree-name[title=\"{parent.Name}\"]")).ToHaveCountAsync(2);

            // The folder's page: no views, Details only (t30-e; a folder had the Compositions list, R5.7's bug)
            await AdminPage.GotoAsync(page, $"/admin/structure/updatecontentype/{inner.Id}");
            await page.Locator(NameBox).WaitForAsync();
            await Assertions.Expect(page.Locator(".zauber-ws-head .zauber-viewbar")).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator(".zauber-ws-inner .zauber-tabcard h2")).ToHaveTextAsync(["Details"]);
            await Assertions.Expect(page.Locator(".zauber-ws-head [data-zauber-actions]")).ToBeVisibleAsync();
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            made.Reverse();
            await DeleteTypesAsync([.. made, parent.Id]);
        }
    }

    [Fact]
    public async Task Copy_type_keeps_compositions()
    {
        var suffix = Suffix();
        var shared = await SaveTypeAsync(Composition($"Flow kept {suffix}", $"flowKept{suffix}", ("Kept title", $"keptTitle{suffix}")));
        var tab = new Tab { Name = "Content", SortOrder = 1 };
        var editor = new ZauberCMS.Components.Editors.TextProperty();
        var original = await SaveTypeAsync(new ContentType
        {
            Name = $"Flow original {suffix}", Alias = $"flowOriginal{suffix}", Icon = "article", CompositionIds = [shared.Id],
            Tabs = [tab, .. new ContentType().Tabs],
            ContentProperties =
            [
                new PropertyType
                {
                    Name = "Intro", Alias = "intro", Component = editor.GetType().FullName, ComponentAlias = editor.Alias,
                    TabId = tab.Id, TabAlias = tab.Alias, SortOrder = 1
                }
            ]
        });
        Guid? copy = null;
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/structure");
            await OpenMenuAsync(page, original.Name!);
            await SidebarTree.ChooseAsync(page, "Copy…");
            await page.Locator(NameBox).WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);

            // An unsaved copy (t30-f): "Copy of …", every tab and property, the composition's row kept, no Actions
            await Assertions.Expect(page.Locator(NameBox)).ToHaveValueAsync($"Copy of {original.Name}");
            await Assertions.Expect(page.Locator(".zauber-ws-inner .zauber-type-prop:not(.is-inherited) input.zauber-type-prop-name")).ToHaveValueAsync("Intro");
            await Assertions.Expect(page.Locator(".zauber-ws-inner .zauber-type-prop.is-inherited input.zauber-type-prop-name")).ToHaveValueAsync("Kept title");
            await Assertions.Expect(page.Locator(".zauber-ws-head [data-zauber-actions]")).ToHaveCountAsync(0);
            await page.Locator("[data-zauber-save]").ClickAsync();
            await AdminPage.WaitForUrlAsync(page, url => url.Contains("/admin/structure/updatecontentype/", StringComparison.OrdinalIgnoreCase));
            copy = Guid.Parse(page.Url[(page.Url.LastIndexOf('/') + 1)..]);

            // Stored as a type of its own with the composition, the property's alias kept under a new id
            var stored = (await GetTypeAsync(copy.Value))!;
            Assert.NotEqual(original.Id, stored.Id);
            Assert.Equal([shared.Id], stored.CompositionIds);
            var property = Assert.Single(stored.ContentProperties);
            Assert.Equal("intro", property.Alias);
            Assert.DoesNotContain(property.Id, original.ContentProperties.Select(p => p.Id));
            await Assertions.Expect(page.Locator(".zauber-ws-inner .zauber-type-prop.is-inherited input.zauber-type-prop-name")).ToHaveValueAsync("Kept title");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            if (copy is { } id)
            {
                await DeleteTypesAsync(id);
            }

            await DeleteTypesAsync(original.Id, shared.Id);
        }
    }

    [Fact]
    public async Task Copy_alias_follows_name()
    {
        var suffix = Suffix();
        var original = await SaveTypeAsync(new ContentType { Name = $"Flow source {suffix}", Alias = $"flowSource{suffix}", Icon = "article" });
        Guid? copy = null;
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, $"/admin/structure/copycontentype/{original.Id}");
            await page.Locator(NameBox).WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);

            // The copy's alias is made from its name, and follows it until the first save (TY-12; was "CopyOf" + alias)
            await Assertions.Expect(page.Locator(AliasText)).ToHaveTextAsync(Alias($"Copy of {original.Name}"));
            var renamed = $"Flow renamed copy {suffix}";
            await page.Locator(NameBox).FillAsync(renamed);
            await Assertions.Expect(page.Locator(AliasText)).ToHaveTextAsync(Alias(renamed));
            await page.Locator("[data-zauber-save]").ClickAsync();
            await AdminPage.WaitForUrlAsync(page, url => url.Contains("/admin/structure/updatecontentype/", StringComparison.OrdinalIgnoreCase));
            copy = Guid.Parse(page.Url[(page.Url.LastIndexOf('/') + 1)..]);
            Assert.Equal(Alias(renamed), (await GetTypeAsync(copy.Value))!.Alias);

            // Saved: the alias stays when the name changes again
            await page.Locator(NameBox).FillAsync($"Flow other name {suffix}");
            await Assertions.Expect(page.Locator(AliasText)).ToHaveTextAsync(Alias(renamed));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            if (copy is { } id)
            {
                await DeleteTypesAsync(id);
            }

            await DeleteTypesAsync(original.Id);
        }
    }

    // ---- R5.12: a composition's Used by (t08-a, t08-b) and COMP-12 ----

    [Fact]
    public async Task Composition_settings_lists_used_by_and_header_count()
    {
        var suffix = Suffix();
        var shared = await SaveTypeAsync(Composition($"Flow share {suffix}", $"flowShare{suffix}", ("Share title", $"shareTitle{suffix}")));
        var unused = await SaveTypeAsync(Composition($"Flow lone {suffix}", $"flowLone{suffix}", ("Lone title", $"loneTitle{suffix}")));
        var news = await SaveTypeAsync(new ContentType { Name = $"Flow b news {suffix}", Alias = $"flowBNews{suffix}", CompositionIds = [shared.Id], Icon = "newspaper" });
        var event_ = await SaveTypeAsync(new ContentType { Name = $"Flow a event {suffix}", Alias = $"flowAEvent{suffix}", CompositionIds = [shared.Id], Icon = "event" });
        var card = await SaveTypeAsync(new ContentType { Name = $"Flow c card {suffix}", Alias = $"flowCCard{suffix}", IsElementType = true, CompositionIds = [shared.Id], Icon = "style" });
        await site.Data.AllowUnderLegalAsync(event_.Id);
        var first = await SavePageAsync(event_, $"Flow event one {suffix}");
        var second = await SavePageAsync(event_, $"Flow event two {suffix}");
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenTypeAsync(page, shared.Id);

            // The header counts the types that use it (t08-a); the Design view says changes reach them
            var link = page.Locator(".zauber-ws-head .zauber-ws-meta .zauber-type-usedby-link");
            await Assertions.Expect(link).ToHaveTextAsync(new System.Text.RegularExpressions.Regex("Used by 3 content types$"));
            await Assertions.Expect(page.Locator(".zauber-ws-inner [role=note]")).ToContainTextAsync(
                $"Changes here apply to the 3 content types that use {shared.Name}. Their editors see these properties, locked, on the Design view.");

            // The link shows Settings, its list's heading focused (t08-b): each type a link, with its pages under it
            await link.ClickAsync();
            var heading = page.Locator("#typeUsedByHeading");
            await Assertions.Expect(heading).ToBeFocusedAsync();
            await Assertions.Expect(heading).ToHaveTextAsync("Used by 3 content types");
            await Assertions.Expect(page.Locator(".zauber-ws-inner .zauber-tabcard h2")).ToHaveTextAsync(["Details", "Used by 3 content types"]);
            var rows = page.GetByRole(AriaRole.List, new() { Name = "Used by 3 content types" }).Locator("li");
            await Assertions.Expect(rows.Locator("a")).ToHaveTextAsync([event_.Name!, news.Name!, card.Name!]);
            await Assertions.Expect(rows.Locator(".zauber-type-usedby-meta")).ToHaveTextAsync(["2 pages", "0 pages", "Element type"]);
            await Assertions.Expect(rows.First.Locator("a")).ToHaveAttributeAsync("href", $"/admin/structure/updatecontentype/{event_.Id}");
            // The heading scrolled into view starts the band's scroll-driven raise, which runs while scrolled: axe at once
            await RecycleBinPageTests.AssertNoAxeViolationsAsync(page);

            // One unused: no header count, and Settings says so
            await OpenTypeAsync(page, unused.Id);
            await Assertions.Expect(page.Locator(".zauber-type-usedby-link")).ToHaveCountAsync(0);
            await page.Locator(".zauber-ws-head .zauber-viewbar [role=radio]").Filter(new() { HasText = "Settings" }).ClickAsync();
            await Assertions.Expect(heading).ToHaveTextAsync("Used by");
            await Assertions.Expect(page.Locator(".zauber-type-usedby-none")).ToHaveTextAsync("No content types use it.");

            // A type that takes it on, saved elsewhere: the composition's page counts it (the change event)
            await OpenTypeAsync(page, shared.Id);
            var other = await context.NewPageAsync();
            await OpenTypeAsync(other, news.Id);
            await other.Locator(".zauber-ws-head .zauber-viewbar [role=radio]").Filter(new() { HasText = "Settings" }).ClickAsync();
            await other.Locator($"li.rz-multiselect-item[aria-label^=\"{shared.Name}\"]").ClickAsync();
            await Assertions.Expect(Dialog(other).Locator("h2")).ToHaveTextAsync($"Remove {shared.Name} from {news.Name}?");
            await Dialog(other).GetByRole(AriaRole.Button, new() { Name = "Remove", Exact = true }).ClickAsync();
            await other.Locator("[data-zauber-save]").ClickAsync();
            await Assertions.Expect(link).ToHaveTextAsync(new System.Text.RegularExpressions.Regex("Used by 2 content types$"));
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await site.Data.DeletePageAsync(first.Id);
            await site.Data.DeletePageAsync(second.Id);
            await DeleteTypesAsync(news.Id, event_.Id, card.Id, shared.Id, unused.Id);
        }
    }

    // COMP-12: a type page open when a composition it uses is saved shows the composition as saved, keeping its own edits
    [Fact]
    public async Task Type_page_shows_its_composition_as_saved()
    {
        var suffix = Suffix();
        var shared = await SaveTypeAsync(Composition($"Flow live {suffix}", $"flowLive{suffix}", ("Live title", $"liveTitle{suffix}")));
        var type = await SaveTypeAsync(new ContentType { Name = $"Flow user {suffix}", Alias = $"flowUser{suffix}", CompositionIds = [shared.Id], Icon = "web" });
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var typePage = await context.NewPageAsync();
            await OpenTypeAsync(typePage, type.Id);
            var inherited = typePage.Locator(".zauber-type-prop.is-inherited input.zauber-type-prop-name");
            await Assertions.Expect(inherited).ToHaveValueAsync("Live title");
            // An edit of the type's own, not saved
            await typePage.Locator(".zauber-ws-head input.zauber-name-input").FillAsync($"Flow user edited {suffix}");

            // The composition's property renamed and saved on its own page
            var compositionPage = await context.NewPageAsync();
            await OpenTypeAsync(compositionPage, shared.Id);
            await compositionPage.Locator("input.zauber-type-prop-name").FillAsync("Live heading");
            await compositionPage.Locator("[data-zauber-save]").ClickAsync();
            await Assertions.Expect(compositionPage.Locator(".zauber-toasts > .zauber-toast")).ToContainTextAsync("saved");

            // The type's page shows it as saved, its own edit still there
            await Assertions.Expect(inherited).ToHaveValueAsync("Live heading");
            await Assertions.Expect(typePage.Locator(".zauber-ws-head input.zauber-name-input")).ToHaveValueAsync($"Flow user edited {suffix}");
            await AdminPage.AssertNoErrorAsync(typePage);
        }
        finally
        {
            await DeleteTypesAsync(type.Id, shared.Id);
        }
    }

    // ---- Keyboard (guide §14.2): each panel and dialog of the flows works from the keyboard alone ----

    [Fact]
    public async Task Type_flows_by_keyboard()
    {
        var suffix = Suffix();
        var folder = await SaveTypeAsync(new ContentType { Name = $"Keys folder {suffix}", Alias = $"keysFolder{suffix}", IsFolder = true, Icon = "folder" });
        var type = await SaveTypeAsync(new ContentType { Name = $"Keys type {suffix}", Alias = $"keysType{suffix}", ParentId = folder.Id });
        Guid? imported = null;
        try
        {
            var json = await site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IContentService>().ExportContentTypeAsync(type.Alias!));
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/structure");
            await SidebarTree.ExpandAsync(page, SidebarTree.Row(page, folder.Name!));

            // Move: The top level by Enter, then Tab to Move and Enter
            await OpenMenuAsync(page, type.Name!);
            await SidebarTree.ChooseAsync(page, "Move…");
            var panel = await SidebarTree.PanelAsync(page);
            var top = panel.Locator(".zauber-place-top");
            await top.FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(top).ToHaveAttributeAsync("aria-pressed", "true");
            var move = panel.GetByRole(AriaRole.Button, new() { Name = "Move", Exact = true });
            await TabToAsync(page, move);
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator("[data-zauber-panel]")).ToHaveCountAsync(0);
            Assert.Null((await GetTypeAsync(type.Id))!.ParentId);

            // A refusal: Close has the focus, Enter closes it
            await OpenMenuAsync(page, "Feature block");
            await SidebarTree.ChooseAsync(page, "Delete");
            await Assertions.Expect(Dialog(page).Locator(".zauber-dlg-btns button")).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(Dialog(page)).ToHaveCountAsync(0);

            // Import: the chooser is a Tab stop; the file read, the card has the focus, then Remove, Cancel, Import
            await DeleteTypesAsync(type.Id);
            await AdminPage.GotoAsync(page, "/admin/structure");
            panel = await OpenImportAsync(page, "Content types");
            await page.WaitForFunctionAsync("() => !!document.activeElement?.closest('[data-zauber-panel]')");
            var input = panel.Locator("input[type=file]");
            await TabToAsync(page, input);
            await input.SetInputFilesAsync(new FilePayload
            {
                Name = "keys.json", MimeType = "application/json", Buffer = System.Text.Encoding.UTF8.GetBytes(json!)
            });
            await Assertions.Expect(panel.Locator(".zauber-import-file")).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(panel.GetByRole(AriaRole.Button, new() { Name = "Remove keys.json" })).ToBeFocusedAsync();
            var import = panel.GetByRole(AriaRole.Button, new() { Name = "Import", Exact = true });
            await TabToAsync(page, import);
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast")).ToContainTextAsync($"'{type.Name}' imported");
            imported = (await site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<IContentService>()
                .QueryContentTypesAsync(new QueryContentTypesParameters { WhereClause = x => x.Alias == type.Alias })).Items.Single())).Id;
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypesAsync(type.Id);
            if (imported is { } id)
            {
                await DeleteTypesAsync(id);
            }

            await DeleteTypesAsync(folder.Id);
        }
    }

    // ---- helpers ----

    // Tab (at most 15 times) until the target has the focus: it is reached in the page's order
    private static async Task TabToAsync(IPage page, ILocator target)
    {
        for (var i = 0; i < 15 && !await target.EvaluateAsync<bool>("e => e === document.activeElement"); i++)
        {
            await page.Keyboard.PressAsync("Tab");
        }

        await Assertions.Expect(target).ToBeFocusedAsync();
    }

    // Axe once a dialog's or panel's opening (and a button's hover fade) has finished: a colour read mid-fade fails
    private static async Task AxeAsync(IPage page)
    {
        await AxeReport.SettledAsync(page);
        await RecycleBinPageTests.AssertNoAxeViolationsAsync(page);
    }

    private static string Suffix() => Guid.NewGuid().ToString("N")[..6];

    private const string NameBox = ".zauber-ws-head input.zauber-name-input";
    private const string AliasText = ".zauber-ws-head .zauber-ws-meta .zauber-alias .zauber-alias-text";

    // The alias the type page makes from a name (RV-311: camel case)
    private static string Alias(string name) => new ZauberCMS.Core.Extensions.SlugHelper(new ZauberCMS.Core.Extensions.SlugHelper.Config
    {
        CharacterReplacements = new Dictionary<string, string> { { " ", "" } },
        UseCamelCase = true
    }).GenerateSlug(name);

    private Task<ContentType> TypeByAliasAsync(string alias) =>
        site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<IContentService>().QueryContentTypesAsync(
            new QueryContentTypesParameters
            {
                IncludeFolders = true, IncludeElementTypes = true, IncludeCompositions = true, WhereClause = x => x.Alias == alias
            })).Items.Single());

    // A type's page, drawn
    private static async Task OpenTypeAsync(IPage page, Guid id)
    {
        await AdminPage.GotoAsync(page, $"/admin/structure/updatecontentype/{id}");
        await page.Locator(".zauber-ws-head input.zauber-name-input").WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
    }

    // A composition with one tab and the given text box properties
    private static ContentType Composition(string name, string alias, params (string Name, string Alias)[] properties)
    {
        var tab = new Tab { Name = name, SortOrder = 50, IsCompositionTab = true };
        var type = new ContentType { Name = name, Alias = alias, Icon = "link", IsComposition = true };
        type.Tabs.Add(tab);
        var editor = new ZauberCMS.Components.Editors.TextProperty();
        foreach (var (propertyName, propertyAlias) in properties)
        {
            type.ContentProperties.Add(new PropertyType
            {
                Name = propertyName, Alias = propertyAlias, Component = editor.GetType().FullName, ComponentAlias = editor.Alias,
                TabId = tab.Id, TabAlias = tab.Alias, SortOrder = type.ContentProperties.Count + 1, IsFromComposition = true
            });
        }

        return type;
    }

    private static async Task OpenMenuAsync(IPage page, string name)
    {
        var row = SidebarTree.Row(page, name);
        await row.WaitForAsync();
        await (await SidebarTree.ActionAsync(row, "more")).ClickAsync();
    }

    private static async Task<ILocator> OpenImportAsync(IPage page, string caption)
    {
        await page.Locator($".rz-sidebar button[aria-label=\"Actions for {caption}\"]").ClickAsync();
        await SidebarTree.ChooseAsync(page, "Import…");
        var panel = await SidebarTree.PanelAsync(page);
        await Assertions.Expect(panel).ToContainTextAsync(caption);
        return panel;
    }

    private static async Task AssertCloseOnlyAsync(ILocator dialog)
    {
        var buttons = dialog.Locator(".zauber-dlg-btns button");
        await Assertions.Expect(buttons).ToHaveTextAsync(["Close"]);
        await Assertions.Expect(buttons).ToBeFocusedAsync();
        Assert.Contains("rz-primary", await buttons.GetAttributeAsync("class") ?? "");
        Assert.DoesNotContain("rz-danger", await dialog.InnerHTMLAsync());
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
