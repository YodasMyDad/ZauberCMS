using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Radzen;
using ZauberCMS.Components.Admin.Layout;
using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Components.ContextMenus;
using ZauberCMS.Components.ContextMenus.ContentMenus;
using ZauberCMS.Components.ContextMenus.SectionNavGroups;
using ZauberCMS.Components.Seo;
using ZauberCMS.Components.Shared;
using ZauberCMS.Components.Tests.Accessibility;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Services;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Sections.Interfaces;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// Phase 10ui-2f (Roadmap D440–D445): the Sort panel by keyboard (ZA-546), the Actions menu on the content type, role
/// and user pages (ZP-230), every editing side panel a form with Cancel beside Save (ZP-231), and the small gaps of
/// ZA-549 (a new type's title, a missing role or user, the Settings start page, the SEO checker's status).
/// </summary>
public class EditorPanelFixesTests
{
    private static Content Item(string name, int sortOrder) => new() { Name = name, SortOrder = sortOrder };

    private static List<string?> Names(IEnumerable<Content> items) => items.Select(x => x.Name).ToList();

    [Fact]
    public void ZA546_up_moves_an_item_one_place_and_only_the_sort_orders_it_has_to_change()
    {
        List<Content> items = [Item("Alpha", 1), Item("Beta", 2), Item("Gamma", 3), Item("Delta", 4)];
        var order = new SortChildrenOrder<Content>(items);

        Assert.True(order.Move(items[2], -1));

        Assert.Equal(["Alpha", "Gamma", "Beta", "Delta"], Names(order.Shown));
        // Nothing is written until Save: a Cancel leaves the items as they were
        Assert.Equal([1, 2, 3, 4], items.Select(x => x.SortOrder));
        var changed = order.Apply();
        // Gamma takes Alpha's + 1, Beta the one after it; Delta, already above, keeps its number (D350)
        Assert.Equal(["Gamma", "Beta"], Names(changed));
        Assert.Equal([1, 3, 2, 4], items.Select(x => x.SortOrder));
    }

    [Fact]
    public void ZA546_the_first_does_not_go_up_and_the_last_does_not_go_down()
    {
        List<Content> items = [Item("Alpha", 1), Item("Beta", 2)];
        var order = new SortChildrenOrder<Content>(items);

        Assert.False(order.Move(items[0], -1));
        Assert.False(order.Move(items[1], 1));
        Assert.False(order.HasChanges);
        Assert.Empty(order.Apply());
    }

    [Fact]
    public void D440_a_move_undone_is_no_change()
    {
        List<Content> items = [Item("Alpha", 1), Item("Beta", 2), Item("Gamma", 3)];
        var order = new SortChildrenOrder<Content>(items);

        order.Move(items[0], 1);
        Assert.True(order.HasChanges);
        order.Move(items[0], -1);

        Assert.False(order.HasChanges);
        Assert.Equal(["Alpha", "Beta", "Gamma"], Names(order.Shown));
        Assert.Empty(order.Apply());
    }

    [Fact]
    public void D440_a_drag_puts_the_item_where_it_was_dropped_and_writes_only_it_where_a_gap_allows()
    {
        List<Content> items = [Item("Alpha", 1), Item("Beta", 2), Item("Gamma", 3), Item("Delta", 4)];
        var order = new SortChildrenOrder<Content>(items);

        Assert.True(order.MoveTo(0, 3));

        Assert.Equal(["Beta", "Gamma", "Delta", "Alpha"], Names(order.Shown));
        Assert.Equal(["Alpha"], Names(order.Apply()));
        Assert.Equal(5, items[0].SortOrder);
        Assert.False(order.MoveTo(9, 0));
    }

    [Fact]
    public void D440_items_that_share_a_sort_order_are_given_their_own_from_the_move_on()
    {
        // Pages never sorted all have 0: the move numbers the row it moves and those it passes, and nothing before
        List<Content> items = [Item("Alpha", 0), Item("Beta", 0), Item("Gamma", 0), Item("Delta", 0)];
        var order = new SortChildrenOrder<Content>(items);

        order.Move(items[3], -1);

        Assert.Equal(["Alpha", "Beta", "Delta", "Gamma"], Names(order.Shown));
        // Save then numbers the tie before it too (Alpha and Beta), so the stored order is the one shown
        Assert.Equal(["Beta", "Delta", "Gamma"], Names(order.Apply()));
        Assert.Equal([0, 1, 3, 2], items.Select(x => x.SortOrder));
    }

    [Fact]
    public void D440_items_given_out_of_sort_order_are_shown_by_sort_order_and_moved_as_shown()
    {
        List<Content> items = [Item("Gamma", 3), Item("Alpha", 1), Item("Beta", 2)];
        var order = new SortChildrenOrder<Content>(items);

        Assert.Equal(["Alpha", "Beta", "Gamma"], Names(order.Shown));
        Assert.False(order.HasChanges);
        Assert.True(order.Move(items[0], -1));
        Assert.Equal(["Alpha", "Gamma", "Beta"], Names(order.Shown));
    }

    [Fact]
    public void D440_save_gives_rows_that_still_share_a_sort_order_the_order_shown()
    {
        // A tie left stored is broken by each list its own way (the tree by date created): Save numbers it as shown
        List<Content> items = [Item("Alpha", 0), Item("Beta", 0), Item("Gamma", 5)];
        var order = new SortChildrenOrder<Content>(items);

        Assert.False(order.HasChanges);
        Assert.Equal(["Beta"], Names(order.Apply()));
        Assert.Equal([0, 1, 5], items.Select(x => x.SortOrder));
    }

    [Fact]
    public async Task ZA594_a_page_s_sort_reads_its_unpublished_children_and_is_offered_on_an_unpublished_page()
    {
        var reads = new List<ZauberCMS.Core.Content.Parameters.GetContentParameters>();
        await using var services = MenuServices(Fake<IContentService>.Create((method, args) => method.Name switch
        {
            nameof(IContentService.GetContentAsync) => Read(reads, args![0]!),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        var menu = ActivatorUtilities.CreateInstance<SortContentContextMenu>(services);
        var draft = new Content { Name = "Draft", Published = false };
        var args = TreeContextMenuSource.ArgsFor(draft, draft.Name, 0, 0);
        var panels = new List<string>();

        // Offered only on a published page before
        Assert.True(menu.CanShowContextMenu(args));
        await menu.ContextMenuAction(args, new MenuItemEventArgs(), services.GetRequiredService<NavigationManager>(),
            services.GetRequiredService<ContextMenuService>(), CancelledPanels(panels));

        Assert.True(Assert.Single(reads).IncludeUnpublished);
        // With no children the panel opens and says so (R3.16, c10-g): it was a "Hmmmm" toast
        Assert.Equal(["Sort children"], panels);
    }

    [Fact]
    public async Task ZA843_sort_children_of_a_page_deleted_meanwhile_says_so_and_opens_nothing()
    {
        await using var services = MenuServices(Fake<IContentService>.Create((method, _) => method.Name switch
        {
            // Deleted for good in another admin since the tree drew it
            nameof(IContentService.GetContentAsync) => Task.FromResult<Content?>(null),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        var menu = ActivatorUtilities.CreateInstance<SortContentContextMenu>(services);
        var gone = new Content { Name = "Gone" };
        var args = TreeContextMenuSource.ArgsFor(gone, gone.Name, 0, 0);

        // It threw a NullReferenceException (dbContent!.Children)
        await menu.ContextMenuAction(args, new MenuItemEventArgs(), services.GetRequiredService<NavigationManager>(),
            services.GetRequiredService<ContextMenuService>(), NoModals());

        var toast = Assert.Single(services.GetRequiredService<NotificationService>().Messages);
        Assert.Equal(NotificationSeverity.Error, toast.Severity);
    }

    [Fact]
    public async Task ZA594_the_root_sort_reads_every_root_page_the_unpublished_too_in_sort_order()
    {
        var queries = new List<QueryContentParameters>();
        await using var services = MenuServices(Fake<IContentService>.Create((method, args) => method.Name switch
        {
            nameof(IContentService.QueryContentAsync) => Query(queries, args![0]!),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        var action = ActivatorUtilities.CreateInstance<SortRootContentContextMenu>(services);
        var panels = new List<string>();

        await action.ContextMenuAction(new MenuItemEventArgs(), services.GetRequiredService<NavigationManager>(),
            services.GetRequiredService<ContextMenuService>(), CancelledPanels(panels));

        // Opened with one root page too, as Umbraco's Sort children of the root is (R3.16)
        Assert.Equal(["Sort children"], panels);

        // It read the 100 published root pages updated last
        var query = Assert.Single(queries);
        Assert.True(query.RootContentOnly);
        Assert.True(query.IncludeUnpublished);
        Assert.Equal(GetContentsOrderBy.SortOrder, query.OrderBy);
        Assert.Equal(int.MaxValue, query.AmountPerPage);
    }

    [Fact]
    public async Task ZA781_a_page_the_sort_could_not_save_is_named_in_the_toast_with_the_reason()
    {
        // The second root page's new place is refused; the first saves
        List<Content> roots = [new Content { Name = "Website", SortOrder = 0 }, new Content { Name = "Shop", SortOrder = 1 }];
        await using var services = MenuServices(Fake<IContentService>.Create((method, args) => method.Name switch
        {
            nameof(IContentService.QueryContentAsync) => Task.FromResult(new ZauberCMS.Core.Shared.Models.PaginatedList<Content>
                { Items = roots }),
            nameof(IContentService.SaveContentAsync) => Task.FromResult(
                ((SaveContentParameters)args![0]!).Content!.Name == "Shop"
                    ? new ZauberCMS.Core.Shared.Models.HandlerResult<Content>
                    {
                        Messages = [new ZauberCMS.Core.Shared.Models.ResultMessage("The page is locked", ZauberCMS.Core.Shared.Models.ResultMessageType.Error)]
                    }
                    : new ZauberCMS.Core.Shared.Models.HandlerResult<Content> { Success = true }),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        var action = ActivatorUtilities.CreateInstance<SortRootContentContextMenu>(services);
        // The panel's Sort, the pages in their order
        var sorted = Fake<Blazored.Modal.Services.IModalService>.Create((method, _) =>
            method.Name != nameof(Blazored.Modal.Services.IModalService.Show)
                ? throw new InvalidOperationException($"{method.Name} was not expected")
                : Fake<Blazored.Modal.IModalReference>.Create((reference, _) => reference.Name switch
                {
                    "get_Result" => Task.FromResult(Blazored.Modal.Services.ModalResult.Ok(roots.ToList())),
                    _ => throw new InvalidOperationException($"{reference.Name} was not expected")
                }));

        await action.ContextMenuAction(new MenuItemEventArgs(), services.GetRequiredService<NavigationManager>(),
            services.GetRequiredService<ContextMenuService>(), sorted);

        // Titled "Error" before: what was not done to what, the service's reason its text (UI guide §6.7)
        var toast = Assert.Single(services.GetRequiredService<NotificationService>().Messages);
        Assert.Equal((NotificationSeverity.Error, "'Shop' not sorted", "The page is locked"), (toast.Severity, toast.Summary, toast.Detail));
    }

    [Fact]
    public void ZA596_a_stored_domain_is_deleted_only_once_its_name_is_confirmed()
    {
        var source = Source("Admin/ContentSection/Dialogs/CultureDomains.razor");
        var delete = source[source.IndexOf("private async Task Delete(Domain domain)", StringComparison.Ordinal)..];

        // A click deleted it and its redirects at once, and the panel's Cancel did not bring it back. Our confirm
        // (R3.9), its verb red: the delete can't be undone (R3.16)
        var confirm = delete.IndexOf("Title = L[\"content_deleteDomainTitle\", DeleteTarget(domain)]", StringComparison.Ordinal);
        Assert.True(confirm > 0 && confirm < delete.IndexOf("ContentService.DeleteDomainAsync", StringComparison.Ordinal));
        Assert.Contains("_saved.ContainsKey(domain.Id) && !await ConfirmService.ConfirmAsync(", delete, StringComparison.Ordinal);
        Assert.Contains("Danger = true", delete, StringComparison.Ordinal);
    }

    private static ServiceProvider MenuServices(IContentService content) =>
        AdminRenderer.CreateServices(services =>
        {
            AdminRenderer.AddActionsMenuServices(services);
            services.AddSingleton(content);
            services.AddSingleton(Fake<IMembershipService>.Create((method, _) => method.Name switch
            {
                nameof(IMembershipService.GetCurrentUserAsync) => Task.FromResult<ZauberCMS.Core.Membership.Models.User?>(null),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));
        });

    // A side panel's title for each one opened, each closed at once with Cancel
    private static Blazored.Modal.Services.IModalService CancelledPanels(List<string> titles) =>
        Fake<Blazored.Modal.Services.IModalService>.Create((method, args) =>
        {
            if (method.Name != nameof(Blazored.Modal.Services.IModalService.Show) || args![0] is not string title)
            {
                throw new InvalidOperationException($"{method.Name} was not expected");
            }

            titles.Add(title);
            return Fake<Blazored.Modal.IModalReference>.Create((reference, _) => reference.Name switch
            {
                "get_Result" => Task.FromResult(Blazored.Modal.Services.ModalResult.Cancel()),
                _ => throw new InvalidOperationException($"{reference.Name} was not expected")
            });
        });

    private static Blazored.Modal.Services.IModalService NoModals() =>
        Fake<Blazored.Modal.Services.IModalService>.Create((method, _) =>
            throw new InvalidOperationException($"{method.Name} was not expected"));

    // A page with no children: the panel says so (R3.16)
    private static Task<Content?> Read(List<ZauberCMS.Core.Content.Parameters.GetContentParameters> reads, object parameters)
    {
        reads.Add((ZauberCMS.Core.Content.Parameters.GetContentParameters)parameters);
        return Task.FromResult<Content?>(new Content { Name = "Draft" });
    }

    // One root page: the panel lists it (R3.16)
    private static Task<ZauberCMS.Core.Shared.Models.PaginatedList<Content>> Query(List<QueryContentParameters> queries, object parameters)
    {
        queries.Add((QueryContentParameters)parameters);
        return Task.FromResult(new ZauberCMS.Core.Shared.Models.PaginatedList<Content> { Items = [new Content { Name = "Website" }] });
    }

    [Fact]
    public async Task ZA546_up_on_a_row_moves_it_and_a_polite_status_says_where_it_went()
    {
        List<Content> items = [Item("Alpha", 1), Item("Beta", 2), Item("Gamma", 3)];
        await using var site = await RenderSortPanelAsync(items);

        await site.Renderer.RaiseAsync(Button(site.Renderer, "Move Gamma up"), "onclick", new MouseEventArgs());

        Assert.Equal(["Alpha", "Gamma", "Beta"], RowNames(site.Renderer));
        var status = site.Renderer.Elements().Single(e => e["role"] == "status");
        Assert.Equal("polite", status["aria-live"]);
        Assert.Equal("Gamma moved to position 2 of 3", status.Text);
        Assert.Equal(3, items[2].SortOrder);

        await site.Renderer.RaiseAsync(Button(site.Renderer, "Move Alpha down"), "onclick", new MouseEventArgs());
        Assert.Equal(["Gamma", "Alpha", "Beta"], RowNames(site.Renderer));
        Assert.Equal("Alpha moved to position 2 of 3", site.Renderer.Elements().Single(e => e["role"] == "status").Text);
        Assert.Empty(site.Renderer.Errors);
    }

    [Fact]
    public async Task ZA546_every_row_has_up_and_down_named_with_its_item_and_the_panel_is_a_form_with_cancel()
    {
        await using var site = await RenderSortPanelAsync([Item("Alpha", 1), Item("Beta", 2)]);
        var elements = site.Renderer.Elements();

        foreach (var name in new[] { "Alpha", "Beta" })
        {
            Assert.Equal("button", Button(site.Renderer, $"Move {name} up")["type"]);
            Assert.Equal("button", Button(site.Renderer, $"Move {name} down")["type"]);
        }

        Assert.Contains(elements, e => e.Name == "form" && e.Handlers.ContainsKey("onsubmit"));
        Assert.Contains(elements, e => e.Name == "button" && e["type"] == "submit" && e.Text.Contains("Save", StringComparison.Ordinal));
        Assert.Contains(elements, e => e.Name == "button" && e["type"] == "button" && e.Text.Contains("Cancel", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ZP231_a_footer_in_a_form_has_cancel_then_the_form_s_submit_save()
    {
        var html = await AdminRenderer.RenderAsync<AdminFooterActions>(services => services.AddRadzenComponents(),
            new Dictionary<string, object?>
            {
                [nameof(AdminFooterActions.SaveSubmitsForm)] = true,
                [nameof(AdminFooterActions.Cancel)] = EventCallback.Factory.Create<MouseEventArgs>(this, () => { })
            });

        var cancel = html.IndexOf(">Cancel<", StringComparison.Ordinal);
        var save = html.IndexOf(">Save<", StringComparison.Ordinal);
        Assert.True(cancel >= 0 && cancel < save, html);
        // Save is the form's submit (Enter in a box saves); Cancel is a plain button, so it sends nothing
        var buttons = Regex.Matches(html, "<button[^>]*>").Select(m => m.Value).ToList();
        Assert.Contains(buttons, b => b.Contains("type=\"submit\"", StringComparison.Ordinal) && b.Contains("rz-primary", StringComparison.Ordinal));
        Assert.Contains(buttons, b => b.Contains("type=\"button\"", StringComparison.Ordinal) && b.Contains("rz-base", StringComparison.Ordinal));
    }

    /// <summary>
    /// True when <paramref name="source"/> is a panel on the one form pattern of a property's settings (UI redesign
    /// R5.5): it gives its rows and its save to PropertySettingsForm, whose form, footer (Save its submit) and Cancel
    /// (asking before edits go) are checked here; it has no form, footer or submit button of its own.
    /// </summary>
    internal static bool IsOnSettingsFormPattern(string source, string panel)
    {
        if (!source.Contains("<PropertySettingsForm ", StringComparison.Ordinal))
        {
            return false;
        }

        Assert.Matches("<PropertySettingsForm OnSave=\"[A-Za-z]+\"", source);
        Assert.DoesNotContain("<form", source, StringComparison.Ordinal);
        Assert.DoesNotContain("<AdminFooterActions", source, StringComparison.Ordinal);
        Assert.DoesNotContain("ButtonType.Submit", source, StringComparison.Ordinal);

        var form = Source("Editors/Settings/PropertySettingsForm.razor");
        Assert.Contains("<form class=\"zauber-settings-form\" @onsubmit=\"SubmitAsync\" @onsubmit:preventDefault>", form, StringComparison.Ordinal);
        Assert.Contains("<AdminFooterActions SaveSubmitsForm=\"true\" SaveText=\"@SaveText\" Cancel=\"@CancelAsync\"/>", form, StringComparison.Ordinal);
        Assert.Contains("Panel?.RequestCloseAsync()", form, StringComparison.Ordinal);
        Assert.True(form.LastIndexOf("</form>", StringComparison.Ordinal) > form.LastIndexOf("<AdminFooterActions", StringComparison.Ordinal),
            $"{panel}: PropertySettingsForm's footer is not inside its form");
        return true;
    }

    // Every editing side panel of these folders (Editors and MediaSection are 10ui-2d's)
    public static TheoryData<string> EditingPanels =>
    [
        "Admin/Shared/SortChilden.razor",
        "Admin/Shared/Dialogs/ChangeAlias.razor",
        "Admin/Shared/Dialogs/PropertyValidationSettings.razor",
        "Admin/SettingsSection/Dialogs/CreateLanguage.razor",
        "Admin/SettingsSection/Dialogs/SaveLanguageDictionary.razor",
        "Admin/StructureSection/Dialogs/AddTab.razor",
        "Admin/StructureSection/Dialogs/MoveContentType.razor",
        "Admin/UsersSection/Dialogs/ChangePassword.razor",
        "Admin/UsersSection/Dialogs/UpdateRoles.razor",
        "Admin/ContentSection/Dialogs/CopyContent.razor",
        "Admin/ContentSection/Dialogs/MoveContent.razor",
        "Admin/ContentSection/Dialogs/CultureDomains.razor",
        "Admin/ContentSection/Dialogs/RestrictAccess.razor",
        "Seo/Dialogs/AddEditRedirect.razor",
        "Seo/Dialogs/NewSitemap.razor"
    ];

    [Theory]
    [MemberData(nameof(EditingPanels))]
    public void ZP231_an_editing_panel_is_a_form_whose_footer_submits_with_cancel_beside_it(string panel)
    {
        var source = Source(panel);
        if (IsOnSettingsFormPattern(source, panel))
        {
            return;
        }

        Assert.Matches("<form @onsubmit=\"[A-Za-z]+\" @onsubmit:preventDefault>", source);
        Assert.Contains("<AdminFooterActions SaveSubmitsForm=\"true\" ", source, StringComparison.Ordinal);
        Assert.Contains("Cancel=\"@(() => BlazoredModal.RequestCloseAsync())\"", source, StringComparison.Ordinal);
        Assert.True(source.IndexOf("</form>", StringComparison.Ordinal) > source.IndexOf("<AdminFooterActions", StringComparison.Ordinal),
            $"{panel}: the footer is not inside the form");
        // No other submit button: the domains panel's Add domain was one, and in a form it would save the panel
        Assert.DoesNotContain("ButtonType.Submit", source, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("StructureSection/ContentTypeEditor.razor", "LoadStoredTypeAsync")]
    [InlineData("UsersSection/RoleEditor.razor", "LoadStoredRoleAsync")]
    [InlineData("UsersSection/UserEditor.razor", "LoadStoredUserAsync")]
    public void ZP230_an_editor_s_header_ends_with_the_actions_menu_of_its_stored_item(string page, string loader)
    {
        var source = Source("Admin/" + page);
        var actions = Regex.Match(source, "<Actions>(?<body>.*?)</Actions>", RegexOptions.Singleline).Groups["body"].Value;

        // At the end of the header's tools, the editing tools before it (Umbraco's workspace entity actions)
        var menu = actions.IndexOf($"<EntityActionsMenu LoadItem=\"@{loader}\"", StringComparison.Ordinal);
        Assert.True(menu > 0, $"{page}: no Actions menu in the header");
        Assert.DoesNotContain("<RadzenButton", actions[menu..], StringComparison.Ordinal);
        Assert.Contains("<RadzenButton", actions[..menu], StringComparison.Ordinal);
    }

    [Fact]
    public void ZA590_saving_a_content_type_keeps_the_parent_it_is_stored_under()
    {
        var source = Source("Admin/StructureSection/ContentTypeEditor.razor");
        var save = source[source.IndexOf("private async Task Save()", StringComparison.Ordinal)..];

        // A Move from the Actions menu or the tree since the page opened was undone by the page's next Save
        Assert.Matches(@"GetContentTypeAsync\(new GetContentTypeParameters \{ Id = ContentType\.Id \}\) is \{ \} stored\)\s*\{[^}]*ContentType\.ParentId = stored\.ParentId;", save);
        Assert.True(save.IndexOf("stored.ParentId", StringComparison.Ordinal) < save.IndexOf("SaveContentTypeAsync", StringComparison.Ordinal));
    }

    [Fact]
    public void ZA591_the_move_content_type_panel_keeps_the_type_where_it_is_unless_a_folder_or_the_root_is_chosen()
    {
        var menu = Source("ContextMenus/Structure/MoveContentTypeContextMenu.cs");
        var panel = Source("Admin/StructureSection/Dialogs/MoveContentType.razor");

        // Save with no folder chosen gave Guid.Empty, the root: a type in a folder left it unasked
        Assert.Contains("{ nameof(MoveContentType.ParentId), baseItem.ParentId! }", menu, StringComparison.Ordinal);
        Assert.Contains("<TreeButton Icon=\"start\" Name=\"@L[\"content_moveToRoot\"]\" OnClick=\"SetAsRoot\"/>", panel, StringComparison.Ordinal);
        Assert.Matches(@"SetAsRoot\(\)\s*\{\s*await BlazoredModal\.CloseAsync\(ModalResult\.Ok\(Guid\.Empty\)\);", panel);
    }

    [Theory]
    [InlineData("structure_createElementType", "Create element type")]
    [InlineData("structure_createComposition", "Create composition")]
    [InlineData("structure_createFolder", "Create folder")]
    public void ZA549_a_new_element_type_composition_or_folder_is_titled_as_what_it_is(string key, string english)
    {
        var source = Source("Admin/StructureSection/ContentTypeEditor.razor");

        Assert.Contains($"L[\"{key}\"]", source, StringComparison.Ordinal);
        using var services = AdminRenderer.CreateServices(_ => { });
        Assert.Equal(english, services
            .GetRequiredService<Microsoft.Extensions.Localization.IStringLocalizer<ZauberCMS.Core.Localization.ZauberText>>()[key].Value);
        // The page's title and its h1 both say it
        Assert.Contains(": CreateTitle)</PageTitle>", source, StringComparison.Ordinal);
        Assert.Contains("? headerName : CreateTitle)\">", source, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("UsersSection/RoleEditor.razor", "Role = await MembershipService.GetRoleAsync", "membership_roleNotFound", "AdminUsersBaseUrl")]
    [InlineData("UsersSection/UserEditor.razor", "User = await MembershipService.GetUserAsync", "membership_userNotFound", "AdminUsersBaseUrl")]
    [InlineData("StructureSection/ContentTypeEditor.razor", "var contentType = await ContentService.GetContentTypeAsync", "content_contentTypeDoesNotExist", "AdminStructureBaseUrl")]
    public void ZA549_ZA592_an_item_that_is_not_there_is_said_once_the_page_is_drawn_and_the_page_goes_back(string page,
        string load, string key, string url)
    {
        var source = Source("Admin/" + page);
        var after = source[source.IndexOf(load, StringComparison.Ordinal)..];
        var check = after[..after.IndexOf("return;", StringComparison.Ordinal)];
        var afterRender = Regex.Match(source, @"protected override void OnAfterRender\(bool firstRender\)\s*\{(?<body>.*?)\n    \}",
            RegexOptions.Singleline).Groups["body"].Value;

        // The role and user pages were empty with nothing said (the content type page says so and leaves, ZA-453);
        // said in the first render, the notification went with the page the navigation loaded again (ZA-592)
        Assert.Contains($"_missing = L[\"{key}\"];", check, StringComparison.Ordinal);
        Assert.Contains("ToastError(message);", afterRender, StringComparison.Ordinal);
        Assert.Contains($"NavigationManager.ToSiteUrl(Urls.{url})", afterRender, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ZA549_the_seo_checker_has_a_polite_status_for_its_results()
    {
        var html = await AdminRenderer.RenderAsync<SeoChecker>(services =>
        {
            services.AddRadzenComponents();
            services.AddSingleton<ExtensionManager>();
            services.AddSingleton(Fake<IHttpClientFactory>.Create((method, _) =>
                throw new InvalidOperationException($"{method.Name} was not expected")));
        });

        // Visually hidden, read politely (the row's scope attribute from SortRows.razor.css may follow, R1.6)
        Assert.Matches("<div class=\"zauber-visually-hidden\" role=\"status\" aria-live=\"polite\" aria-atomic=\"true\"[^>]*></div>", html);
    }

    private static RenderedElement Button(InteractiveRenderer renderer, string label) =>
        renderer.Elements().Single(e => e.Name == "button" && e["aria-label"] == label);

    // The rows in the order the list draws them (the renderer lists elements by component, not in the page's order)
    private static List<string?> RowNames(InteractiveRenderer renderer) =>
        renderer.Components<SortableList<Content>>().Single().Items.Select(x => x.Name).ToList();

    private static async Task<RenderedSite> RenderSortPanelAsync(List<Content> items)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IJSRuntime, ModuleJs>();
        services.AddSingleton<NavigationManager, LockableNavigationManager>();
        services.AddSingleton<IImageUrlGenerator, ImageResizeUrlGenerator>();
        services.AddRadzenComponents();
        AdminRenderer.AddImportedServices(services);
        var provider = services.BuildServiceProvider();
        var renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        await renderer.RenderAsync<SortChilden<Content>>(new Dictionary<string, object?>
        {
            [nameof(SortChilden<Content>.Items)] = items
        });
        return new RenderedSite(provider, renderer);
    }

    internal static string Source(string relativeToComponents)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ZauberCMS.sln")))
        {
            directory = directory.Parent;
        }

        var root = directory?.FullName ?? throw new InvalidOperationException("ZauberCMS.sln not found above the test output.");
        return File.ReadAllText(Path.Combine(root, "ZauberCMS.Components", relativeToComponents));
    }

    private sealed class RenderedSite(ServiceProvider provider, InteractiveRenderer renderer) : IAsyncDisposable
    {
        public InteractiveRenderer Renderer { get; } = renderer;

        public async ValueTask DisposeAsync()
        {
            await Renderer.DisposeAsync();
            await provider.DisposeAsync();
        }
    }

    // The sortable list's script: a module whose calls do nothing
    private sealed class ModuleJs : IJSRuntime, IJSObjectReference
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => Result<TValue>();

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            Result<TValue>();

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        private ValueTask<TValue> Result<TValue>() =>
            typeof(TValue) == typeof(IJSObjectReference) ? new((TValue)(object)this) : default;
    }
}

/// <summary>
/// The Actions menu on the content type, role and user pages (ZP-230, Roadmap D441) and the Settings start page's
/// dashboards (ZA-549, D444). These tests set the assemblies discovery scans (a static list), so they run on their own.
/// </summary>
[Collection(ScannedAssembliesCollection.Name)]
public class EditorPanelDiscoveryTests
{
    [Fact]
    public async Task D441_a_page_of_a_tree_with_items_has_the_actions_button_and_one_whose_tree_has_none_has_no_button()
    {
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(EntityActionsMenu).Assembly]);
        try
        {
            var contentType = await RenderMenuAsync(Constants.Sections.Trees.StructureContentTypeTree, Constants.Sections.StructureSection);
            var role = await RenderMenuAsync(Constants.Sections.Trees.UsersTree, Constants.Sections.UsersSection,
                RoleNode("Editor"));
            var adminRole = await RenderMenuAsync(Constants.Sections.Trees.UsersTree, Constants.Sections.UsersSection,
                RoleNode(Constants.Roles.AdminRoleName));
            var none = await RenderMenuAsync("PluginTreeWithNoItems", "pluginSectionWithNoItems");

            Assert.Contains("aria-haspopup=\"menu\"", contentType, StringComparison.Ordinal);
            // The Users tree has its Delete items now (ZP-280, D473), so the role and user pages have the button
            Assert.Contains("aria-haspopup=\"menu\"", role, StringComparison.Ordinal);
            // A tree with no items, or none for the item (nobody deletes Admin): a button that could only say "No
            // actions" is not shown
            Assert.DoesNotContain("<button", none, StringComparison.Ordinal);
            Assert.DoesNotContain("<button", adminRole, StringComparison.Ordinal);
        }
        finally
        {
            AssemblyManager.SetAssemblies(previous);
        }
    }

    [Fact]
    public void D441_a_plugin_s_item_for_the_users_tree_is_offered_on_the_role_and_user_pages()
    {
        var plugin = new UsersTreeItem();

        var menus = TreeContextMenuSource.Select([plugin], Constants.Sections.UsersSection, Constants.Sections.Trees.UsersTree,
            actionsMenu: true);

        Assert.Same(plugin, Assert.Single(menus));
    }

    [Fact]
    public async Task ZA549_the_settings_start_page_counts_the_dashboards_the_user_sees_whatever_the_case_of_their_alias()
    {
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(EditorPanelDiscoveryTests).Assembly]);
        try
        {
            await using var services = AdminRenderer.CreateServices(s => s.AddAuthorizationCore().AddSingleton<ExtensionManager>());
            var extensions = services.GetRequiredService<ExtensionManager>();
            var authorization = services.GetRequiredService<IAuthorizationService>();
            var policies = services.GetRequiredService<IAuthorizationPolicyProvider>();

            var forAdmin = await SectionDashboards.ForSectionAsync(extensions, Constants.Sections.SettingsSection,
                Person(Constants.Roles.AdminRoleName), authorization, policies);
            var forEditor = await SectionDashboards.ForSectionAsync(extensions, Constants.Sections.SettingsSection,
                Person("Editor"), authorization, policies);

            Assert.Equal(["Admin only", "Lower case"], forAdmin.Values.Select(d => d.TabName).Order());
            // Only the one the editor may open: the page was empty when it counted the other too
            Assert.Equal("Lower case", Assert.Single(forEditor).Value.TabName);
        }
        finally
        {
            AssemblyManager.SetAssemblies(previous);
        }
    }

    private static ClaimsPrincipal Person(string role) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.Name, "someone"), new Claim(ClaimTypes.Role, role)], "Test"));

    private static ZauberCMS.Core.Shared.Models.TreeBranch RoleNode(string name) => new()
        { Id = Guid.NewGuid(), Name = name, BranchType = typeof(ZauberCMS.Core.Membership.Models.Role) };

    private static Task<string> RenderMenuAsync(string treeAlias, string section, object? item = null) =>
        AdminRenderer.RenderAsync<EntityActionsMenu>(AdminRenderer.AddActionsMenuServices, new Dictionary<string, object?>
        {
            [nameof(EntityActionsMenu.LoadItem)] = (Func<Task<object?>>)(() => Task.FromResult<object?>(item ?? new ContentType())),
            [nameof(EntityActionsMenu.TreeAlias)] = treeAlias,
            [nameof(EntityActionsMenu.Section)] = section
        });

    /// <summary>A plugin's item for the Users tree (built here, not discovered: discovery tests count the test
    /// assembly's tree items).</summary>
    private sealed class UsersTreeItem : ITreeContextMenu
    {
        public List<string> Sections { get; } = [];
        public List<string> TreeAlias { get; } = [Constants.Sections.Trees.UsersTree];
        public string Text(TreeItemContextMenuEventArgs args) => "Export";
        public string Icon(TreeItemContextMenuEventArgs args) => "download";
        public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;
        public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) => true;

        public Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e, NavigationManager navigationManager,
            ContextMenuService contextMenuService, Blazored.Modal.Services.IModalService modalService) => Task.CompletedTask;

        public int SortOrder => 0;
    }

    /// <summary>A plugin's Settings dashboard whose alias is not in the section's case.</summary>
    public sealed class LowerCaseSettingsDashboard : ComponentBase, ISectionDashboard
    {
        public string TabName => "Lower case";
        public int SortOrder => 1;
        public string SectionAlias => Constants.Sections.SettingsSection.ToLowerInvariant();
    }

    /// <summary>A plugin's Settings dashboard for administrators only.</summary>
    [Authorize(Roles = Constants.Roles.AdminRoleName)]
    public sealed class AdminOnlySettingsDashboard : ComponentBase, ISectionDashboard
    {
        public string TabName => "Admin only";
        public int SortOrder => 2;
        public string SectionAlias => Constants.Sections.SettingsSection;
    }
}
