using System.Reflection;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Blazored.Modal;
using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Radzen;
using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Components.Admin.Shared.Dialogs;
using ZauberCMS.Components.Admin.StructureSection;
using ZauberCMS.Components.ContextMenus;
using ZauberCMS.Components.ContextMenus.Structure;
using ZauberCMS.Components.ContextMenus.UsersMenus;
using ZauberCMS.Components.Shared;
using ZauberCMS.Components.Tests.Editors;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Membership.Parameters;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Sections.Models;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Services;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// Phase 10ui-2i: Restore to another place (ZP-262, Roadmap D470), Delete as a tree action of the Structure and
/// Users trees with the pages leaving (ZP-280, D473), and the content type page following a change made elsewhere
/// (ZA-598, D472).
/// </summary>
public class RestoreAndDeleteActionsTests
{
    // ZP-262 ------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task ZP262_a_page_whose_parent_is_live_or_a_root_page_is_restored_where_it_was_without_a_question()
    {
        var parent = new Content { Name = "Home" };
        var child = new Content { Name = "News", ParentId = parent.Id, Deleted = true };
        var root = new Content { Name = "Old root", Deleted = true };
        var modal = new RecordingModalService(ModalResult.Cancel());

        var underLive = await RecycleBinRestore.ChooseContentPlaceAsync(Contents(parent, child, root), modal, Text, child.Id);
        var atRoot = await RecycleBinRestore.ChooseContentPlaceAsync(Contents(parent, child, root), modal, Text, root.Id);

        Assert.Same(RestorePlace.Original, underLive);
        Assert.Same(RestorePlace.Original, atRoot);
        Assert.Empty(modal.Opened);
    }

    [Fact]
    public async Task ZP262_a_page_under_a_binned_page_asks_where_to_put_it_and_restores_to_the_place_chosen()
    {
        var type = new ContentType { Name = "Article", AllowAtRoot = false };
        var parent = new Content { Name = "Old section", Deleted = true };
        var child = new Content { Name = "News", ParentId = parent.Id, Deleted = true, ContentTypeId = type.Id };
        var home = Guid.NewGuid();

        var chosen = new RecordingModalService(ModalResult.Ok(home));
        var toPlace = await RecycleBinRestore.ChooseContentPlaceAsync(Contents(type, parent, child), chosen, Text, child.Id);
        var top = await RecycleBinRestore.ChooseContentPlaceAsync(Contents(type, parent, child),
            new RecordingModalService(ModalResult.Ok(Guid.Empty)), Text, child.Id);
        var cancelled = await RecycleBinRestore.ChooseContentPlaceAsync(Contents(type, parent, child),
            new RecordingModalService(ModalResult.Cancel()), Text, child.Id);

        var (panel, title, parameters) = Assert.Single(chosen.Opened);
        Assert.Equal(typeof(RestoreToPlace), panel);
        Assert.Equal("Restore News", title);
        Assert.Equal("News", parameters[nameof(RestoreToPlace.ItemName)]);
        Assert.Equal("Old section", parameters[nameof(RestoreToPlace.ParentName)]);
        Assert.Equal(false, parameters[nameof(RestoreToPlace.IsMedia)]);
        // A type not allowed at the root is offered no top level, as Move refuses the root for it
        Assert.Equal(false, parameters[nameof(RestoreToPlace.AllowTopLevel)]);
        Assert.Equal(new RestorePlace(true, home), toPlace);
        Assert.Equal(new RestorePlace(true, null), top);
        Assert.Null(cancelled);
    }

    [Fact]
    public async Task ZP262_a_media_item_in_a_binned_or_gone_folder_asks_and_the_restore_carries_the_place()
    {
        var folder = new MediaItem { Name = "Old", MediaType = MediaType.Folder, Deleted = true };
        var photo = new MediaItem { Name = "Photo", ParentId = folder.Id, Deleted = true };
        var orphan = new MediaItem { Name = "Orphan", ParentId = Guid.NewGuid(), Deleted = true };
        var target = Guid.NewGuid();
        var modal = new RecordingModalService(ModalResult.Ok(target));

        var place = await RecycleBinRestore.ChooseMediaPlaceAsync(Media(folder, photo, orphan), modal, Text, photo.Id);
        var gone = await RecycleBinRestore.ChooseMediaPlaceAsync(Media(folder, photo, orphan), modal, Text, orphan.Id);
        var parameters = RecycleBinRestore.MediaParameters(photo.Id, place!);

        Assert.Equal(2, modal.Opened.Count);
        Assert.Equal("Old", modal.Opened[0].Parameters[nameof(RestoreToPlace.ParentName)]);
        Assert.Equal(true, modal.Opened[0].Parameters[nameof(RestoreToPlace.IsMedia)]);
        // The folder it was in is gone: the panel says so (no folder name)
        Assert.False(modal.Opened[1].Parameters.ContainsKey(nameof(RestoreToPlace.ParentName)));
        Assert.Equal(new RestorePlace(true, target), gone);
        Assert.Equal((photo.Id, true, (Guid?)target), (parameters.MediaId, parameters.ChangeParent, parameters.ParentId));
        var original = RecycleBinRestore.MediaParameters(photo.Id, RestorePlace.Original);
        Assert.False(original.ChangeParent);
    }

    [Fact]
    public async Task ZP262_the_restore_panel_saves_only_a_place_chosen_and_offers_the_top_level_when_allowed()
    {
        await using var site = await PanelSite.CreateAsync();
        var panel = await site.OpenAsync(new Dictionary<string, object>
        {
            [nameof(RestoreToPlace.ItemName)] = "News", [nameof(RestoreToPlace.ParentName)] = "Old section"
        });

        Assert.Contains(site.Renderer.Elements(), e => e.Text.Contains("News was in Old section, which is in the recycle bin.", StringComparison.Ordinal));
        // Nothing chosen: Save is disabled and the status says what to do
        Assert.True(site.SaveButton().Attributes.ContainsKey("disabled"));
        Assert.Contains(site.Renderer.Elements(), e => e["role"] == "status" && e.Text.Contains("Choose the top level or an item in the tree.", StringComparison.Ordinal));

        await site.Renderer.RaiseAsync(site.Renderer.Elements().Single(e => e.Name == "button" && e.Text.Contains("The top level", StringComparison.Ordinal)),
            "onclick", new MouseEventArgs());
        Assert.Contains(site.Renderer.Elements(), e => e["role"] == "status" && e.Text.Contains("News will be restored at the top level.", StringComparison.Ordinal));
        Assert.False(site.SaveButton().Attributes.ContainsKey("disabled"));
        await site.Renderer.RaiseAsync(site.Renderer.Elements().Single(e => e.Name == "form"), "onsubmit", EventArgs.Empty);

        var result = await panel.Result;
        Assert.True(result.Confirmed);
        Assert.Equal(Guid.Empty, result.Data);

        await using var noTop = await PanelSite.CreateAsync();
        await noTop.OpenAsync(new Dictionary<string, object>
        {
            [nameof(RestoreToPlace.ItemName)] = "News", [nameof(RestoreToPlace.AllowTopLevel)] = false
        });
        Assert.DoesNotContain(noTop.Renderer.Elements(), e => e.Name == "button" && e.Text.Contains("The top level", StringComparison.Ordinal));
        Assert.Contains(noTop.Renderer.Elements(), e => e.Text.Contains("The place News was in no longer exists.", StringComparison.Ordinal));
        Assert.Contains(noTop.Renderer.Elements(), e => e["role"] == "status" && e.Text.Contains("Choose a page in the tree.", StringComparison.Ordinal));
    }

    // ZP-280 ------------------------------------------------------------------------------------------------------

    [Fact]
    public void ZP280_delete_is_offered_on_content_types_and_folders_on_every_role_but_admin_and_on_users()
    {
        var types = new DeleteContentTypeContextMenu(null!, null!, null!, null!, null!, null!, Text);
        // An administrator, who may delete any role but Admin (ZA-1212: the access service's rule for what is shown)
        var roles = new DeleteRoleContextMenu(null!, new ZauberCMS.Core.Sections.Services.BackOfficeAccessService(null!, null!, null!, null!, null!),
            new SignedIn(), null!, null!, null!, Text);
        var me = new User { Id = Guid.NewGuid(), UserName = "me" };
        var users = new DeleteUserContextMenu(null!, null!, new SignedIn(me.Id), null!, null!, null!, Text);

        Assert.True(types.CanShowContextMenu(Args(new ContentType { Name = "Page" })));
        Assert.True(types.CanShowContextMenu(Args(new ContentType { Name = "Shared", IsFolder = true })));
        Assert.Equal([Constants.Sections.Trees.StructureContentTypeTree, Constants.Sections.Trees.StructureElementTypeTree,
            Constants.Sections.Trees.StructureCompositionsTree], types.TreeAlias);
        Assert.True(roles.CanShowContextMenu(Args(RoleNode("Editor"))));
        // Nobody deletes Admin (D68); a role's users' node under Users is not the role
        Assert.False(roles.CanShowContextMenu(Args(RoleNode(Constants.Roles.AdminRoleName))));
        Assert.False(roles.CanShowContextMenu(Args(new TreeBranch { Name = "Editor", BranchType = typeof(User) })));
        Assert.True(users.CanShowContextMenu(Args(new User { Id = Guid.NewGuid(), UserName = "someone" })));
        Assert.False(users.CanShowContextMenu(Args(RoleNode("Editor"))));
        // Never on your own account: the service refuses it, so the item would be dead UI (R7.7, RV-42)
        Assert.False(users.CanShowContextMenu(Args(me)));
        Assert.All(new[] { types.Text(Args(null)), roles.Text(Args(null)), users.Text(Args(null)) }, t => Assert.Equal("Delete", t));
    }

    [Fact]
    public async Task ZP280_a_delete_the_editor_may_not_make_deletes_nothing_and_says_why()
    {
        var deleted = new List<string>();
        var membership = Fake<IMembershipService>.Create((method, _) =>
        {
            deleted.Add(method.Name);
            return Task.FromResult(new HandlerResult<Role> { Success = true });
        });
        var access = Fake<IBackOfficeAccessService>.Create((method, _) => method.Name switch
        {
            nameof(IBackOfficeAccessService.CanDeleteRoleAsync) => Task.FromResult(BackOfficeAccessResult.Deny("Not one of your roles")),
            nameof(IBackOfficeAccessService.CanEditUserAsync) => Task.FromResult(BackOfficeAccessResult.Deny("An administrator")),
            nameof(IBackOfficeAccessService.CanOpenSectionAsync) => Task.FromResult(false),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        });
        var content = Fake<IContentService>.Create((method, _) => throw new InvalidOperationException($"{method.Name} was not expected"));
        var notifications = new NotificationService();
        var appState = new AppState();

        await new DeleteRoleContextMenu(membership, access, new SignedIn(), null!, notifications, appState, Text)
            .ContextMenuAction(Args(RoleNode("Editor")), new MenuItemEventArgs(), null!, new ContextMenuService(null), null!);
        await new DeleteUserContextMenu(membership, access, new SignedIn(), null!, notifications, appState, Text)
            .ContextMenuAction(Args(new User { UserName = "boss" }), new MenuItemEventArgs(), null!, new ContextMenuService(null), null!);
        await new DeleteContentTypeContextMenu(content, access, new SignedIn(), null!, notifications, appState, Text)
            .ContextMenuAction(Args(new ContentType { Name = "Page" }), new MenuItemEventArgs(), null!, new ContextMenuService(null), null!);

        // Asked before the question, as the pages asked (D27, D68): nothing deleted, the reason said under a title
        // that names what was not deleted (UI guide §6.7, ZA-781)
        Assert.Empty(deleted);
        Assert.Equal([("'Editor' not deleted", "Not one of your roles"), ("'boss' not deleted", "An administrator"),
                ("'Page' not deleted", "You cannot delete content types: you may not open Structure.")],
            notifications.Messages.Select(m => (m.Summary, m.Detail)));
    }

    [Fact]
    public async Task ZP280_a_confirmed_role_delete_deletes_it_and_tells_the_users_section()
    {
        var role = RoleNode("Editor");
        var deleted = new List<Guid>();
        var membership = Fake<IMembershipService>.Create((method, args) =>
        {
            Assert.Equal(nameof(IMembershipService.DeleteRoleAsync), method.Name);
            deleted.Add(((DeleteRoleParameters)args![0]!).Id);
            return Task.FromResult(new HandlerResult<Role> { Success = true });
        });
        var access = Fake<IBackOfficeAccessService>.Create((_, _) => Task.FromResult(BackOfficeAccessResult.Allow));
        var dialogs = new DialogService(new EditorAndMediaFixesTests.RecordingNavigationManager(), new NoScripts());
        var notifications = new NotificationService();
        var appState = new AppState();
        var changes = new List<string>();
        Func<User?, string, Task> onChanged = (_, by) =>
        {
            changes.Add(by);
            return Task.CompletedTask;
        };
        appState.OnUserChanged += onChanged;

        var action = new DeleteRoleContextMenu(membership, access, new SignedIn(), dialogs, notifications, appState, Text)
            .ContextMenuAction(Args(role), new MenuItemEventArgs(), null!, new ContextMenuService(null), null!);
        // Asked first; nothing is deleted before the answer
        Assert.Empty(deleted);
        dialogs.Close(true);
        await action;

        Assert.Equal([role.Id], deleted);
        Assert.Equal(["admin"], changes);
        Assert.Equal("'Editor' deleted", Assert.Single(notifications.Messages).Summary);
        appState.OnUserChanged -= onChanged;
    }

    [Theory]
    [InlineData("Admin/StructureSection/ContentTypeEditor.razor", "OnContentTypeChanged")]
    [InlineData("Admin/UsersSection/RoleEditor.razor", "OnUserChanged")]
    [InlineData("Admin/UsersSection/UserEditor.razor", "OnUserChanged")]
    public void ZP280_the_editors_delete_from_their_actions_only_and_leave_when_their_item_is_gone(string page, string change)
    {
        var source = EditorPanelFixesTests.Source(page);
        var actions = Regex.Match(source, "<Actions>(?<body>.*?)</Actions>", RegexOptions.Singleline).Groups["body"].Value;

        // Delete is the trees' item in the Actions menu (D441), not a button of the page's own
        Assert.DoesNotContain("ButtonStyle.Danger", actions, StringComparison.Ordinal);
        Assert.DoesNotContain("Delete", Regex.Replace(actions, "@\\*.*?\\*@", string.Empty, RegexOptions.Singleline), StringComparison.Ordinal);
        Assert.Contains($"AppState.{change} +=", source, StringComparison.Ordinal);
        Assert.Contains($"AppState.{change} -=", source, StringComparison.Ordinal);
        Assert.Contains("UnsavedChanges.NavigateWithoutAskingAsync", source, StringComparison.Ordinal);
    }

    // ZA-598 ------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task ZA598_with_no_unsaved_edits_the_page_shows_the_type_as_it_was_changed_elsewhere()
    {
        await using var site = await TypeSite.CreateAsync();

        site.Stored!.Name = "Renamed elsewhere";
        await site.ChangedAsync("someone");

        Assert.Equal("Renamed elsewhere", site.NameBox()["value"]);
        Assert.DoesNotContain(site.Renderer.Elements(), e => e.Text.Contains("after you opened it", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ZA598_with_unsaved_edits_the_page_keeps_them_and_says_the_type_changed_with_a_way_to_show_it()
    {
        await using var site = await TypeSite.CreateAsync();
        await site.Renderer.RaiseAsync(site.NameBox(), "onchange", new ChangeEventArgs { Value = "My edit" });

        site.Stored!.Description = "Changed elsewhere";
        await site.ChangedAsync("someone");

        Assert.Equal("My edit", site.NameBox()["value"]);
        Assert.Contains(site.Renderer.Elements(), e => e.Text.Contains("My edit was changed by someone after you opened it", StringComparison.Ordinal));
        var show = site.Renderer.Elements().Single(e => e.Name == "button" && e.Text.Contains("Show the stored type", StringComparison.Ordinal));

        // Shown once "Discard changes?" is answered
        await site.Renderer.RaiseAsync(show, "onclick", new MouseEventArgs());
        Assert.Equal(1, site.Prompt.Asked);
        Assert.Equal("Page", site.NameBox()["value"]);
        Assert.DoesNotContain(site.Renderer.Elements(), e => e.Text.Contains("after you opened it", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ZA598_a_move_or_the_page_s_own_save_is_not_taken_for_a_change_and_keeps_the_edits_quietly()
    {
        await using var site = await TypeSite.CreateAsync();
        await site.Renderer.RaiseAsync(site.NameBox(), "onchange", new ChangeEventArgs { Value = "My edit" });

        // A Move changes only where it is stored, which the page's Save keeps (ZA-590)
        site.Stored!.ParentId = Guid.NewGuid();
        await site.ChangedAsync("someone");

        Assert.Equal("My edit", site.NameBox()["value"]);
        Assert.DoesNotContain(site.Renderer.Elements(), e => e.Text.Contains("after you opened it", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ZP280_a_type_deleted_elsewhere_sends_its_page_to_its_folder_or_the_section_and_says_who()
    {
        var folder = new ContentType { Name = "Shared", IsFolder = true };
        await using var inFolder = await TypeSite.CreateAsync(folder);
        inFolder.Stored = null;
        await inFolder.ChangedAsync("someone");

        await using var atRoot = await TypeSite.CreateAsync();
        atRoot.Stored = null;
        await atRoot.ChangedAsync("admin");

        Assert.Equal($"https://localhost/admin/structure/updatecontentype/{folder.Id}", inFolder.Navigation.Requested, ignoreCase: true);
        Assert.Contains(inFolder.Notifications.Messages, m => m.Summary == "'Page' was deleted by someone");
        Assert.Equal("https://localhost/admin/structure", atRoot.Navigation.Requested);
        // Your own delete says nothing more than its own notification
        Assert.DoesNotContain(atRoot.Notifications.Messages, m => m.Summary?.Contains("deleted by", StringComparison.Ordinal) == true);
    }

    // Helpers -----------------------------------------------------------------------------------------------------

    // ZauberCMS's English text, as the components' L gives it (Roadmap D90)
    private static readonly ServiceProvider TextServices = AdminRenderer.CreateServices(_ => { });
    private static IStringLocalizer<ZauberText> Text => TextServices.GetRequiredService<IStringLocalizer<ZauberText>>();

    // As the tree hands a node's item in (Radzen's setter is internal)
    private static TreeItemContextMenuEventArgs Args(object? value) =>
        value == null ? new TreeItemContextMenuEventArgs() : TreeContextMenuSource.ArgsFor(value, null, 0, 0);

    private static TreeBranch RoleNode(string name) => new()
        { Id = Guid.NewGuid(), Name = name, BranchType = typeof(Role), Url = "/admin/users/editrole" };

    private static IContentService Contents(params object[] stored) => Fake<IContentService>.Create((method, args) => method.Name switch
    {
        nameof(IContentService.GetContentAsync) => Task.FromResult(stored.OfType<Content>()
            .FirstOrDefault(x => x.Id == ((GetContentParameters)args![0]!).Id)),
        nameof(IContentService.GetContentTypeAsync) => Task.FromResult(stored.OfType<ContentType>()
            .FirstOrDefault(x => x.Id == ((GetContentTypeParameters)args![0]!).Id)),
        _ => throw new InvalidOperationException($"{method.Name} was not expected")
    });

    private static IMediaService Media(params MediaItem[] stored) => Fake<IMediaService>.Create((method, args) => method.Name switch
    {
        nameof(IMediaService.GetMediaAsync) => Task.FromResult(stored.FirstOrDefault(x => x.Id == ((GetMediaParameters)args![0]!).Id)),
        _ => throw new InvalidOperationException($"{method.Name} was not expected")
    });

    /// <summary>A modal service that records the panels opened and answers each with <c>answer</c>.</summary>
    private sealed class RecordingModalService(ModalResult answer) : IModalService
    {
        public List<(Type Panel, string Title, Dictionary<string, object?> Parameters)> Opened { get; } = [];

        public IModalReference Show<TComponent>() where TComponent : IComponent => Record<TComponent>(string.Empty, []);
        public IModalReference Show<TComponent>(ModalOptions options) where TComponent : IComponent => Record<TComponent>(string.Empty, []);
        public IModalReference Show<TComponent>(ModalParameters parameters) where TComponent : IComponent => Record<TComponent>(string.Empty, parameters);
        public IModalReference Show<TComponent>(ModalParameters parameters, ModalOptions options) where TComponent : IComponent => Record<TComponent>(string.Empty, parameters);
        public IModalReference Show<TComponent>(string title) where TComponent : IComponent => Record<TComponent>(title, []);
        public IModalReference Show<TComponent>(string title, ModalOptions options) where TComponent : IComponent => Record<TComponent>(title, []);
        public IModalReference Show<TComponent>(string title, ModalParameters parameters) where TComponent : IComponent => Record<TComponent>(title, parameters);
        public IModalReference Show<TComponent>(string title, ModalParameters parameters, ModalOptions options) where TComponent : IComponent => Record<TComponent>(title, parameters);
        public IModalReference Show(Type component) => throw new NotSupportedException();
        public IModalReference Show(Type component, string title) => throw new NotSupportedException();
        public IModalReference Show(Type component, string title, ModalOptions options) => throw new NotSupportedException();
        public IModalReference Show(Type component, string title, ModalParameters parameters) => throw new NotSupportedException();
        public IModalReference Show(Type component, string title, ModalParameters parameters, ModalOptions options) => throw new NotSupportedException();

        private IModalReference Record<TComponent>(string title, IEnumerable<KeyValuePair<string, object?>> parameters)
        {
            Opened.Add((typeof(TComponent), title, parameters.ToDictionary(x => x.Key, x => x.Value)));
            return Fake<IModalReference>.Create((method, _) => method.Name == "get_Result" ? Task.FromResult(answer) : null);
        }
    }

    /// <summary>A user signed in as an administrator named "admin".</summary>
    private sealed class SignedIn(Guid? userId = null) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, "admin"), new Claim(ClaimTypes.Role, Constants.Roles.AdminRoleName),
                    new Claim(ClaimTypes.NameIdentifier, (userId ?? Guid.Empty).ToString())], "Test"))));
    }

    /// <summary>The browser's scripts: an import gives a module whose calls do nothing.</summary>
    private sealed class NoScripts : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => Result<TValue>();

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            Result<TValue>();

        private static ValueTask<TValue> Result<TValue>() =>
            ValueTask.FromResult(typeof(TValue) == typeof(IJSObjectReference)
                ? (TValue)(object)Fake<IJSObjectReference>.Create((method, _) => method.Name == nameof(IAsyncDisposable.DisposeAsync)
                    ? ValueTask.CompletedTask
                    : DefaultValueTask(method.ReturnType))
                : default!);

        private static object? DefaultValueTask(Type returnType) => returnType.IsGenericType
            ? typeof(ValueTask).GetMethod(nameof(ValueTask.FromResult))!.MakeGenericMethod(returnType.GetGenericArguments()[0])
                .Invoke(null, [returnType.GetGenericArguments()[0].IsValueType ? Activator.CreateInstance(returnType.GetGenericArguments()[0]) : null])
            : ValueTask.CompletedTask;
    }

    /// <summary>The restore panel in the admin's side panel host, the trees empty.</summary>
    private sealed class PanelSite : IAsyncDisposable
    {
        private readonly ServiceProvider _provider;

        private PanelSite(ServiceProvider provider)
        {
            _provider = provider;
            Renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        }

        public InteractiveRenderer Renderer { get; }

        public static async Task<PanelSite> CreateAsync()
        {
            var provider = AdminRenderer.CreateServices(services =>
            {
                services.AddRadzenComponents();
                AdminRenderer.AddActionsMenuServices(services);
                services.AddSingleton(Fake<IContentService>.Create((method, _) => method.Name switch
                {
                    nameof(IContentService.GetContentTreeLevelAsync) => Task.FromResult(new TreeLevel<Content>()),
                    _ => throw new InvalidOperationException($"{method.Name} was not expected")
                }));
                services.AddSingleton<IJSRuntime, NoScripts>();
                services.AddSingleton<NavigationManager, LockableNavigationManager>();
                services.AddSingleton<IModalService, ModalService>();
                services.AddSingleton<IUnsavedChangesPrompt>(new UnsavedChangesTests.FakePrompt(true, false));
                services.AddSingleton<IErrorBoundaryLogger, FailingErrorBoundaryLogger>();
            });
            var site = new PanelSite(provider);
            await site.Renderer.RenderAsync<CascadingBlazoredModal>();
            return site;
        }

        public Task<IModalReference> OpenAsync(Dictionary<string, object> parameters) =>
            Renderer.Dispatcher.InvokeAsync(() => _provider.GetRequiredService<IModalService>()
                .OpenSidePanel<RestoreToPlace>("Restore News", parameters));

        public RenderedElement SaveButton() =>
            Renderer.Elements().Single(e => e.Name == "button" && e["type"] == "submit");

        public async ValueTask DisposeAsync()
        {
            Assert.Empty(Renderer.Errors);
            await Renderer.DisposeAsync();
            await _provider.DisposeAsync();
        }
    }

    // A panel's content that throws is caught by the panel's boundary: here, a test failure
    private sealed class FailingErrorBoundaryLogger : IErrorBoundaryLogger
    {
        public ValueTask LogErrorAsync(Exception exception) => throw new InvalidOperationException("The panel failed", exception);
    }

    /// <summary>The content type page for a stored type the test can change, raising the change as an action does.</summary>
    private sealed class TypeSite : IAsyncDisposable
    {
        private readonly ServiceProvider _provider;

        private TypeSite(ServiceProvider provider, ContentType stored)
        {
            _provider = provider;
            Stored = stored;
            Id = stored.Id;
            Renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        }

        public Guid Id { get; }
        public ContentType? Stored { get; set; }
        public InteractiveRenderer Renderer { get; }
        public UnsavedChangesTests.FakePrompt Prompt => (UnsavedChangesTests.FakePrompt)_provider.GetRequiredService<IUnsavedChangesPrompt>();
        public EditorAndMediaFixesTests.RecordingNavigationManager Navigation =>
            (EditorAndMediaFixesTests.RecordingNavigationManager)_provider.GetRequiredService<NavigationManager>();
        public NotificationService Notifications => _provider.GetRequiredService<NotificationService>();

        public static async Task<TypeSite> CreateAsync(ContentType? folder = null)
        {
            var type = new ContentType { Name = "Page", Alias = "page", ParentId = folder?.Id };
            TypeSite? site = null;
            var content = Fake<IContentService>.Create((method, args) => method.Name switch
            {
                // A copy each time, as a read from the database is
                nameof(IContentService.GetContentTypeAsync) => Task.FromResult(((GetContentTypeParameters)args![0]!).Id is var id &&
                                                                             id == folder?.Id
                    ? folder
                    : site?.Stored is { } stored && id == stored.Id ? Copy(stored) : site == null ? Copy(type) : null),
                nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(new PaginatedList<ContentType>()),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            });
            var provider = AdminRenderer.CreateServices(services =>
            {
                AdminRenderer.AddActionsMenuServices(services);
                services.AddSingleton(content);
                services.AddSingleton<ValidateService<ContentType>>();
                services.AddSingleton<IModalService, ModalService>();
                services.AddSingleton(Fake<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>.Create((_, _) => null));
                services.AddSingleton<IJSRuntime, NoScripts>();
                services.AddSingleton<NavigationManager, EditorAndMediaFixesTests.RecordingNavigationManager>();
                services.AddSingleton<IUnsavedChangesPrompt>(new UnsavedChangesTests.FakePrompt(true, false));
            });
            site = new TypeSite(provider, Copy(type));
            await site.Renderer.RenderAsync<ContentTypeEditor>(new Dictionary<string, object?>
            {
                [nameof(ContentTypeEditor.ContentTypeId)] = type.Id
            });
            Assert.Empty(site.Renderer.Errors);
            return site;
        }

        // The stored type changed or deleted (Stored null), as an Actions item or another person tells the admin
        public Task ChangedAsync(string username) =>
            _provider.GetRequiredService<AppState>().NotifyContentTypeChanged(Stored ?? new ContentType { Id = Id }, username);

        public RenderedElement NameBox() => Renderer.Elements().Single(e => e.Name == "input" && e["name"] == "Name");

        private static readonly System.Text.Json.JsonSerializerOptions CopyOptions =
            new() { ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles };

        private static ContentType Copy(ContentType type) => System.Text.Json.JsonSerializer.Deserialize<ContentType>(
            System.Text.Json.JsonSerializer.Serialize(type, CopyOptions), CopyOptions)!;

        public async ValueTask DisposeAsync()
        {
            Assert.Empty(Renderer.Errors);
            await Renderer.DisposeAsync();
            await _provider.DisposeAsync();
        }
    }
}
