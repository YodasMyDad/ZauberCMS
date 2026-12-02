using System.Text.Json;
using AngleSharp.Dom;
using Blazored.Modal;
using Blazored.Modal.Services;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Radzen.Blazor;
using ZauberCMS.Components.Admin;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Dialogs;
using ZauberCMS.Components.Shared;
using ZauberCMS.Components.Tests.Admin;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Components.Trees;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Validation;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The navigation editor (E09, UI redesign R3.17; mock-ups <c>editors/e09-a</c>; RV-34): the items as a tree in the
/// property row, each row its page or link icon, its name and its URL, its "…" and "+" (R2.6); Add as the dashed
/// placeholder and Sort items beside it; its error and read-only states; the row's menu (Create…, Sort children…, a
/// line, a red Delete) and Delete, which asks first. The browser checks are the E2E <c>NavigationEditorTests</c> and
/// <c>PropertyEditorsE08E14Tests.Navigation_saves_and_reloads</c>.
/// </summary>
public class NavigationVisualStateTests
{
    private static readonly Guid StudioPage = Guid.NewGuid();

    // As e09-a: Projects, Studio (a page, with Team and Careers under it) and Instagram, an address
    private static string Sample() => JsonSerializer.Serialize(new List<NavigationItem>
    {
        new() { Name = "Projects", Url = "/projects" },
        new()
        {
            Name = "Studio", Url = "/old-studio", ContentId = StudioPage,
            Children = [new() { Name = "Team", Url = "/studio/team" }, new() { Name = "Careers", Url = "/studio/careers" }]
        },
        new() { Name = "Instagram", Url = "https://www.instagram.com/fenwickhale" }
    });

    private static AdminTestContext Context()
    {
        var context = new AdminTestContext();
        AdminRenderer.AddActionsMenuServices(context.Services);
        // The page a linked item names: its URL is the page's now (the editor syncs it as it opens)
        context.Services.AddSingleton(Fake<IContentService>.Create((method, args) =>
            method.Name == nameof(IContentService.GetContentAsync) && args![0] is GetContentParameters { Id: var id } && id == StudioPage
                ? Task.FromResult<Content?>(new Content { Id = StudioPage, Name = "Studio", Url = "/studio" })
                : throw new InvalidOperationException($"{method.Name} was not expected")));
        return context;
    }

    // The rows drawn, top to bottom: each row's icon, name and URL
    private static List<(string Icon, string Name, string Url)> Rows(IRenderedComponent<CascadingValue<FormValidation>> rendered) =>
        rendered.FindAll(".zauber-navtree .rz-treenode-label").Select(label => (
            label.QuerySelector(".rzi")!.TextContent.Trim(),
            label.QuerySelector(".zauber-navtree-name")!.TextContent,
            label.QuerySelector(".zauber-navtree-url")?.TextContent ?? string.Empty)).ToList();

    [Fact]
    public void Default_the_items_as_a_tree_with_icon_name_and_url_and_each_row_s_actions_then_add_and_sort()
    {
        using var context = Context();
        var host = EditorHost.Render<NavigationProperty>(context, "Main navigation", Sample());

        // A page shows the page icon, an address the link icon; the URL after the name (the page's own, synced)
        var rows = Rows(host.Rendered);
        Assert.Equal(("link", "Projects", "/projects"), rows[0]);
        Assert.Equal(("description", "Studio", "/studio"), rows[1]);
        Assert.Contains(("link", "Team", "/studio/team"), rows);
        Assert.Equal(("link", "Instagram", "https://www.instagram.com/fenwickhale"), rows[^1]);

        // The tree is named by the property, in a control's box
        Assert.Equal("Main navigation", host.Rendered.Find(".zauber-navtree [role=tree]").GetAttribute("aria-label"));
        Assert.DoesNotContain("is-ro", host.Rendered.Find(".zauber-navtree").ClassList);

        // Each row's "…" and "+" (R2.6): out of the Tab order, named by the row
        var studio = host.Rendered.FindAll(".rz-treenode-content")[1];
        var more = studio.QuerySelector("button[aria-label='Actions for Studio']")!;
        var create = studio.QuerySelector("button[aria-label='Create under Studio']")!;
        Assert.Equal("-1", more.GetAttribute("tabindex"));
        Assert.Equal("menu", more.GetAttribute("aria-haspopup"));
        Assert.Equal("false", more.GetAttribute("aria-expanded"));
        Assert.Equal("-1", create.GetAttribute("tabindex"));
        // Studio opens on its items: five rows, each with its "…" and "+"
        Assert.Equal(5, rows.Count);
        Assert.All(host.Rendered.FindAll(".rz-treenode-content"),
            row => Assert.Equal(2, row.QuerySelectorAll(".zauber-node-actions button").Length));

        // Add: the dashed placeholder (Umbraco's look="placeholder"), labelled; Sort items beside it
        var add = host.Rendered.Find(".zauber-navtree-bar > button.zauber-picker-add");
        Assert.Equal("Add item", add.TextContent.Trim().Replace("add", string.Empty, StringComparison.Ordinal).Trim());
        Assert.DoesNotContain("is-invalid", add.ClassList);
        Assert.Null(add.GetAttribute("aria-describedby"));
        var sort = host.Rendered.Find(".zauber-navtree-bar > .rz-button");
        Assert.Contains("Sort items", sort.TextContent, StringComparison.Ordinal);
        Assert.Contains("swap_vert", sort.TextContent, StringComparison.Ordinal);
        Assert.Contains("rz-variant-text", sort.ClassList);
        Assert.DoesNotContain("aria-invalid", host.Rendered.Markup);
    }

    // Bug: an item under another showed the caret that opens items under it when it had none (the levels below the top
    // were given no HasChildren, and Radzen takes every item there for one with children)
    [Fact]
    public void An_item_with_nothing_under_it_has_no_caret_at_any_level()
    {
        using var context = Context();
        var host = EditorHost.Render<NavigationProperty>(context, "Main navigation", Sample());

        var studio = host.Rendered.FindAll(".rz-treenode-content[aria-level='1']")[1];
        Assert.NotNull(studio.QuerySelector(".rz-tree-toggler"));
        var underStudio = host.Rendered.FindAll(".rz-treenode-content[aria-level='2']");
        Assert.Equal(2, underStudio.Count);
        Assert.All(underStudio, row => Assert.Null(row.QuerySelector(".rz-tree-toggler")));
        Assert.All(underStudio, row => Assert.Null(row.GetAttribute("aria-expanded")));
    }

    [Fact]
    public void Error_with_no_items_add_carries_the_danger_edge_and_is_described_by_the_message()
    {
        using var context = Context();
        var host = EditorHost.Render<NavigationProperty>(context, "Main navigation", invalid: true);

        Assert.Equal("true", host.Group.GetAttribute("data-zauber-invalid"));
        Assert.Contains(host.Message, host.Rendered.Find(".zauber-field-message").TextContent);
        // No tree box with no items, and nothing to sort
        Assert.Empty(host.Rendered.FindAll(".zauber-navtree"));
        Assert.Empty(host.Rendered.FindAll(".zauber-navtree-bar > .rz-button"));
        // The editor draws its own error (the group's line is off: zauber-editor-states)
        Assert.NotNull(host.Group.QuerySelector(":scope > .zauber-editor-states"));
        var add = host.Rendered.Find("button.zauber-picker-add");
        Assert.Contains("is-invalid", add.ClassList);
        Assert.Equal(host.MessageId, add.GetAttribute("aria-describedby"));
    }

    [Fact]
    public void Read_only_the_tree_to_read_with_no_row_actions_add_or_sort()
    {
        using var context = Context();
        var host = EditorHost.Render<NavigationProperty>(context, "Main navigation", Sample(), readOnly: true);

        Assert.Contains("is-ro", host.Rendered.Find(".zauber-navtree").ClassList);
        Assert.Equal(("description", "Studio", "/studio"), Rows(host.Rendered)[1]);
        Assert.Empty(host.Rendered.FindAll(".zauber-node-actions"));
        Assert.Empty(host.Rendered.FindAll(".zauber-picker-add"));
        Assert.Empty(host.Rendered.FindAll(".zauber-navtree-bar"));
        Assert.Empty(host.Rendered.FindAll("button"));
    }

    [Fact]
    public async Task The_row_menu_is_create_sort_children_a_line_and_a_red_delete_last()
    {
        using var context = Context();
        var menu = context.Render<AdminContextMenu>();
        var host = EditorHost.Render<NavigationProperty>(context, "Main navigation", Sample());

        // Studio has items under it: Sort children… is there
        await host.Rendered.Find("button[aria-label='Actions for Studio']").ClickAsync(new MouseEventArgs());
        var items = MenuItems(menu);
        Assert.Equal(["Create…", "Sort children…", "|", "Delete"], items);
        Assert.Equal("Actions for Studio", menu.Find(".zauber-action-menu .rz-menu").GetAttribute("aria-label"));
        // No title row: the mock-up draws none
        Assert.Empty(menu.FindAll(".zauber-menu-title"));
        var delete = menu.FindAll(".rz-navigation-item")[^1];
        Assert.Contains("zauber-menu-item--danger", delete.ClassList);
        Assert.Contains("delete", delete.TextContent, StringComparison.Ordinal);
        // While it is open the "…" stays pressed (guide §6.3, tree state 14)
        var more = host.Rendered.Find("button[aria-label='Actions for Studio']");
        Assert.Contains("is-open", more.ClassList);
        Assert.Equal("true", more.GetAttribute("aria-expanded"));
        Assert.Contains("is-open", more.ParentElement!.ClassList);

        // Projects has none: no Sort children…
        await host.Rendered.Find("button[aria-label='Actions for Projects']").ClickAsync(new MouseEventArgs());
        Assert.Equal(["Create…", "|", "Delete"], MenuItems(menu));
        Assert.DoesNotContain("is-open", host.Rendered.Find("button[aria-label='Actions for Studio']").ClassList);
    }

    [Fact]
    public async Task Delete_asks_first_and_cancel_keeps_the_item()
    {
        using var context = Context();
        var dialogs = context.Render<RadzenDialog>();
        var menu = context.Render<AdminContextMenu>();
        var host = EditorHost.Render<NavigationProperty>(context, "Main navigation", Sample());

        await host.Rendered.Find("button[aria-label='Actions for Studio']").ClickAsync(new MouseEventArgs());
        await ClickMenuItemAsync(menu, "Delete");

        // Our confirm: "Delete 'Studio'?", the items under it go too, Cancel first, a red Delete
        var dialog = dialogs.WaitForElement(".rz-dialog.zauber-dlg");
        Assert.Equal("Delete 'Studio'?", dialog.QuerySelector("h2")!.TextContent.Trim());
        Assert.Equal("The item and the items under it are removed from the navigation.",
            dialog.QuerySelector(".zauber-dlg-text")!.TextContent.Trim());
        var buttons = dialog.QuerySelectorAll(".zauber-dlg-btns button").ToList();
        Assert.Equal(["Cancel", "Delete"], buttons.Select(b => b.TextContent.Trim()));
        Assert.Contains("rz-danger", buttons[1].ClassList);
        Assert.DoesNotContain("is-info", dialog.QuerySelector(".zauber-dlg-lead")!.ClassList);

        // Cancel keeps it, and nothing is sent
        await buttons[0].ClickAsync(new MouseEventArgs());
        dialogs.WaitForAssertion(() => Assert.Empty(dialogs.FindAll(".rz-dialog")));
        Assert.Contains(Rows(host.Rendered), r => r.Name == "Studio");
        Assert.Empty(host.Changes);

        // Delete again and confirm: it goes, with the items under it, and the value is sent once without them
        await host.Rendered.Find("button[aria-label='Actions for Studio']").ClickAsync(new MouseEventArgs());
        await ClickMenuItemAsync(menu, "Delete");
        dialog = dialogs.WaitForElement(".rz-dialog.zauber-dlg");
        await dialog.QuerySelectorAll(".zauber-dlg-btns button")[1].ClickAsync(new MouseEventArgs());
        host.Rendered.WaitForAssertion(() => Assert.DoesNotContain(Rows(host.Rendered), r => r.Name == "Studio"));
        var sent = Assert.Single(host.Changes);
        Assert.Equal(["Projects", "Instagram"], JsonSerializer.Deserialize<List<NavigationItem>>(sent)!.Select(i => i.Name));

        // An item with nothing under it says so
        await host.Rendered.Find("button[aria-label='Actions for Projects']").ClickAsync(new MouseEventArgs());
        await ClickMenuItemAsync(menu, "Delete");
        dialog = dialogs.WaitForElement(".rz-dialog.zauber-dlg");
        Assert.Equal("The item is removed from the navigation.", dialog.QuerySelector(".zauber-dlg-text")!.TextContent.Trim());
    }

    // Bug: with its last item deleted the editor sent "[]", which the page's required check took for a value, so a
    // required navigation with no items was saved; it sends nothing (empty), as before the first item was added
    [Fact]
    public async Task A_navigation_whose_last_item_is_deleted_is_empty_so_required_refuses_it()
    {
        using var context = Context();
        var dialogs = context.Render<RadzenDialog>();
        var menu = context.Render<AdminContextMenu>();
        var host = EditorHost.Render<NavigationProperty>(context, "Main navigation",
            JsonSerializer.Serialize(new List<NavigationItem> { new() { Name = "Projects", Url = "/projects" } }));

        var add = host.Rendered.Find("button.zauber-picker-add").GetAttribute("blazor:elementReference");
        await host.Rendered.Find("button[aria-label='Actions for Projects']").ClickAsync(new MouseEventArgs());
        await ClickMenuItemAsync(menu, "Delete");
        await dialogs.WaitForElement(".rz-dialog.zauber-dlg").QuerySelectorAll(".zauber-dlg-btns button")[1]
            .ClickAsync(new MouseEventArgs());

        host.Rendered.WaitForAssertion(() => Assert.Single(host.Changes));
        Assert.Equal(string.Empty, host.Changes[0]);
        // The tree went with it; Add is what is left, and has the focus (after the confirm's Cancel had it)
        Assert.Empty(host.Rendered.FindAll(".zauber-navtree"));
        Assert.Empty(host.Rendered.FindAll(".zauber-navtree-bar > .rz-button"));
        Assert.False(string.IsNullOrEmpty(add));
        host.Rendered.WaitForAssertion(() => Assert.Equal(add,
            ((ElementReference)context.JSInterop.VerifyFocusAsyncInvoke(2)[^1].Arguments[0]!).Id));
    }

    // Bug: a row opened its item once; after the panel closed, the row stayed chosen and a second click on it, or Enter,
    // opened nothing, as Radzen's tree raises no change for the node already chosen
    [Fact]
    public async Task A_row_opens_its_item_again_after_its_panel_closed()
    {
        using var context = Context();
        var opened = new List<(Type Panel, ModalOptions Options)>();
        var modal = Fake<IModalService>.Create((method, args) =>
        {
            if (method.Name == nameof(IModalService.Show) && args is [string, ModalParameters, ModalOptions options])
            {
                opened.Add((method.GetGenericArguments()[0], options));
                return Fake<IModalReference>.Create((m, _) => m.Name == "get_Result"
                    ? Task.FromResult(ModalResult.Cancel())
                    : throw new InvalidOperationException($"{m.Name} was not expected"));
            }

            throw new InvalidOperationException($"{method.Name} was not expected");
        });
        var rendered = context.Render<CascadingValue<IModalService>>(p => p
            .Add(x => x.Value, modal)
            .Add(x => x.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<DynamicContentProperty>(0);
                builder.AddComponentParameter(1, nameof(DynamicContentProperty.ComponentType), typeof(NavigationProperty));
                builder.AddComponentParameter(2, nameof(DynamicContentProperty.PropertyName), "Main navigation");
                builder.AddComponentParameter(3, nameof(DynamicContentProperty.Value), Sample());
                builder.CloseComponent();
            })));

        await ProjectsRow(rendered).ClickAsync(new MouseEventArgs());
        rendered.WaitForAssertion(() => Assert.Single(opened));
        // The item panel: titled by the caller, the item's name under it and its kind's icon (e09-b)
        Assert.Equal(typeof(NavigationItemEditor), opened[0].Panel);
        Assert.Equal("Projects", opened[0].Options.Subtitle);
        Assert.Equal("link", opened[0].Options.Icon);

        await ProjectsRow(rendered).ClickAsync(new MouseEventArgs());
        rendered.WaitForAssertion(() => Assert.Equal(2, opened.Count));
    }

    // Bug (ZA-940): a row that opened its item was left selected (aria-selected="true" and Radzen's selected class)
    // after its panel closed, in a tree that has no selection, so a screen reader read it as chosen; the item opens
    // again on the next click or Enter
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task ZA940_a_row_that_opened_its_item_is_not_left_selected(bool keyboard, bool closesAtOnce)
    {
        using var context = Context();
        var panels = new List<TaskCompletionSource<ModalResult>>();
        var modal = Fake<IModalService>.Create((method, args) =>
        {
            if (method.Name == nameof(IModalService.Show) && args is [string, ModalParameters, ModalOptions])
            {
                var panel = new TaskCompletionSource<ModalResult>();
                panels.Add(panel);
                if (closesAtOnce)
                {
                    panel.SetResult(panels.Count == 1 ? ModalResult.Cancel() : ModalResult.Ok());
                }

                return Fake<IModalReference>.Create((m, _) => m.Name == "get_Result"
                    ? panel.Task
                    : throw new InvalidOperationException($"{m.Name} was not expected"));
            }

            throw new InvalidOperationException($"{method.Name} was not expected");
        });
        var rendered = context.Render<CascadingValue<IModalService>>(p => p
            .Add(x => x.Value, modal)
            .Add(x => x.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<DynamicContentProperty>(0);
                builder.AddComponentParameter(1, nameof(DynamicContentProperty.ComponentType), typeof(NavigationProperty));
                builder.AddComponentParameter(2, nameof(DynamicContentProperty.PropertyName), "Main navigation");
                builder.AddComponentParameter(3, nameof(DynamicContentProperty.Value), Sample());
                builder.CloseComponent();
            })));

        // The first row (Projects) opens its item: a click, or Enter on the tree, whose first row has the keys
        Task Open() => keyboard
            ? rendered.Find(".zauber-navtree [role=tree]").KeyDownAsync(new KeyboardEventArgs { Key = "Enter", Code = "Enter" })
            : ProjectsRow(rendered).ClickAsync(new MouseEventArgs());

        for (var time = 1; time <= 2; time++)
        {
            var opening = Open();
            rendered.WaitForAssertion(() => Assert.Equal(time, panels.Count));
            // Its panel closes (Cancel, then Save): no row is selected, by its state or its look
            panels[^1].TrySetResult(time == 1 ? ModalResult.Cancel() : ModalResult.Ok());
            await opening;
            rendered.WaitForAssertion(() =>
            {
                Assert.Empty(rendered.FindAll(".zauber-navtree [aria-selected='true']"));
                Assert.Empty(rendered.FindAll(".zauber-navtree .rz-treenode-content-selected"));
            });
        }
    }

    // Bug (ZA-941): an item linked to a page showed, and next sent, the page's stored URL ("home"), not its link
    // ("/home"), and only at the top level; a value stored that way before is shown and sent with the slash
    [Fact]
    public async Task ZA941_an_item_linked_to_a_page_is_the_page_s_link_at_every_level_old_values_too()
    {
        using var context = new AdminTestContext();
        AdminRenderer.AddActionsMenuServices(context.Services);
        var home = Guid.NewGuid();
        var team = Guid.NewGuid();
        context.Services.AddSingleton(Fake<IContentService>.Create((method, args) =>
            method.Name == nameof(IContentService.GetContentAsync) && args![0] is GetContentParameters { Id: var id }
                ? Task.FromResult(id == home ? new Content { Id = home, Name = "Home", Url = "home" }
                    : id == team ? new Content { Id = team, Name = "Team", Url = "home/team" } : null)
                : throw new InvalidOperationException($"{method.Name} was not expected")));
        var dialogs = context.Render<RadzenDialog>();
        var menu = context.Render<AdminContextMenu>();
        // As stored before: each page's stored URL; one page gone; a typed address
        var host = EditorHost.Render<NavigationProperty>(context, "Main navigation", JsonSerializer.Serialize(new List<NavigationItem>
        {
            new() { Name = "Home", Url = "home", ContentId = home, Children = [new() { Name = "Team", Url = "home/team", ContentId = team }] },
            new() { Name = "Gone", Url = "blog/gone", ContentId = Guid.NewGuid() },
            new() { Name = "Instagram", Url = "https://www.instagram.com/fenwickhale" }
        }));

        Assert.Equal(["/home", "/home/team", "/blog/gone", "https://www.instagram.com/fenwickhale"],
            Rows(host.Rendered).Select(r => r.Url));

        // The value the editor next sends (here a delete) has the links
        await host.Rendered.Find("button[aria-label='Actions for Gone']").ClickAsync(new MouseEventArgs());
        await ClickMenuItemAsync(menu, "Delete");
        await dialogs.WaitForElement(".rz-dialog.zauber-dlg").QuerySelectorAll(".zauber-dlg-btns button")[1]
            .ClickAsync(new MouseEventArgs());
        host.Rendered.WaitForAssertion(() => Assert.Single(host.Changes));
        var sent = JsonSerializer.Deserialize<List<NavigationItem>>(host.Changes[0])!;
        Assert.Equal(["/home", "https://www.instagram.com/fenwickhale"], sent.Select(i => i.Url));
        Assert.Equal("/home/team", Assert.Single(sent[0].Children).Url);
    }

    // Bug (ZA-941): a page chosen in the item panel set the item's URL to the page's stored URL ("about-us")
    [Fact]
    public async Task ZA941_a_page_chosen_in_the_item_panel_is_stored_as_its_link()
    {
        using var context = new AdminTestContext();
        var opened = new List<ModalParameters>();
        var modal = Fake<IModalService>.Create((method, args) =>
        {
            if (method.Name == nameof(IModalService.Show) && args is [string, ModalParameters parameters, ModalOptions])
            {
                opened.Add(parameters);
                return Fake<IModalReference>.Create((_, _) => null);
            }

            throw new InvalidOperationException($"{method.Name} was not expected");
        });
        var item = new NavigationItem();
        var editor = context.Render<CascadingValue<IModalService>>(p => p
            .Add(c => c.Value, modal)
            .AddChildContent<NavigationItemEditor>(e => e.Add(x => x.NavigationItem, item)));

        editor.FindAll("button").Single(b => b.TextContent.Contains("Choose content", StringComparison.Ordinal)).Click();
        var chosen = Assert.IsType<EventCallback<object>>(Assert.Single(opened).Single(p => p.Key == nameof(ContentTree.ValueChanged)).Value);
        var page = new Content { Id = Guid.NewGuid(), Name = "About us", Url = "about-us" };
        await editor.InvokeAsync(() => chosen.InvokeAsync(page));

        Assert.Equal("/about-us", item.Url);
        Assert.Equal(page.Id, item.ContentId);
        Assert.Equal("/about-us", editor.Find("#navigationItemUrl").TextContent);
    }

    private static IElement ProjectsRow(IRenderedComponent<CascadingValue<IModalService>> rendered) =>
        rendered.FindAll(".rz-treenode-content").First(row => row.TextContent.Contains("Projects", StringComparison.Ordinal));

    // The open menu's items in order, a line as "|"
    private static List<string> MenuItems(IRenderedComponent<AdminContextMenu> menu) =>
        menu.FindAll(".zauber-action-menu li").Select(li => li.GetAttribute("role") == "separator"
            ? "|"
            : li.QuerySelector(".rz-navigation-item-text")!.TextContent.Trim()).ToList();

    private static Task ClickMenuItemAsync(IRenderedComponent<AdminContextMenu> menu, string text) =>
        menu.FindAll(".zauber-action-menu .rz-navigation-item")
            .Single(li => li.QuerySelector(".rz-navigation-item-text")!.TextContent.Trim() == text)
            .QuerySelector(".rz-navigation-item-wrapper")!.ClickAsync(new MouseEventArgs());
}
