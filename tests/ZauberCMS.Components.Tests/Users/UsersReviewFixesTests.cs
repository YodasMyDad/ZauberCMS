using System.Security.Claims;
using AngleSharp.Dom;
using Blazored.Modal;
using Blazored.Modal.Services;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Radzen;
using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Components.Admin.UsersSection;
using ZauberCMS.Components.Admin.UsersSection.Navigation;
using ZauberCMS.Components.ContextMenus;
using ZauberCMS.Components.ContextMenus.UsersMenus;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Shared;
using ZauberCMS.Components.Tests.Editors;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Membership.Parameters;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Sections.Models;
using ZauberCMS.Core.Sections.Services;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Users;

/// <summary>
/// The P7 review's Users findings (lane p7f): the D68 check asked again at the write (ZA-1210), the users list that kept
/// a role no longer at its address (ZA-1211), Delete offered on a role the user can never delete (ZA-1212) and the
/// users list cut back to one page by a change after "Show more" (ZA-1213).
/// </summary>
public class UsersReviewFixesTests
{
    private static readonly ServiceProvider TextServices = AdminRenderer.CreateServices(_ => { });
    private static IStringLocalizer<ZauberText> Text => TextServices.GetRequiredService<IStringLocalizer<ZauberText>>();

    private const string Refused = "Only an administrator can change an administrator.";

    // ---- ZA-1210: asked again at the write ----

    [Fact]
    public async Task ZA1210_a_role_delete_whose_access_goes_while_its_confirm_is_open_deletes_nothing()
    {
        var (access, asked) = AllowedThenRefused(nameof(IBackOfficeAccessService.CanDeleteRoleAsync));
        var deleted = new List<string>();
        var membership = Fake<IMembershipService>.Create((method, _) =>
        {
            deleted.Add(method.Name);
            return Task.FromResult(new HandlerResult<Role> { Success = true });
        });
        var dialogs = new DialogService(new EditorAndMediaFixesTests.RecordingNavigationManager(), new NoScripts());
        var notifications = new NotificationService();

        var action = new DeleteRoleContextMenu(membership, access, new SignedIn(Guid.NewGuid()), dialogs, notifications,
                new AppState(), Text)
            .ContextMenuAction(TreeContextMenuSource.ArgsFor(UsersSectionTree.RoleNode(new Role { Name = "Editor" }), "Editor", 0, 0),
                new MenuItemEventArgs(), null!, new ContextMenuService(null), null!);
        // Allowed when the confirm opened; the editor leaves the role while it is open, then says yes
        Assert.Single(asked);
        dialogs.Close(true);
        await action;

        Assert.Empty(deleted);
        Assert.Equal(2, asked.Count);
        Assert.Equal([("'Editor' not deleted", Refused)], notifications.Messages.Select(m => (m.Summary, m.Detail)));
    }

    [Fact]
    public async Task ZA1210_a_user_delete_whose_access_goes_while_its_confirm_is_open_deletes_nothing()
    {
        var (access, asked) = AllowedThenRefused(nameof(IBackOfficeAccessService.CanEditUserAsync));
        var deleted = new List<string>();
        var membership = Fake<IMembershipService>.Create((method, _) =>
        {
            deleted.Add(method.Name);
            return Task.FromResult(new HandlerResult<User> { Success = true });
        });
        var dialogs = new DialogService(new EditorAndMediaFixesTests.RecordingNavigationManager(), new NoScripts());
        var notifications = new NotificationService();

        var action = new DeleteUserContextMenu(membership, access, new SignedIn(Guid.NewGuid()), dialogs, notifications,
                new AppState(), Text)
            .ContextMenuAction(TreeContextMenuSource.ArgsFor(new User { Id = Guid.NewGuid(), UserName = "boss" }, null, 0, 0),
                new MenuItemEventArgs(), null!, new ContextMenuService(null), null!);
        // Allowed when the confirm opened; the user is made an administrator while it is open, then the editor says yes
        Assert.Single(asked);
        dialogs.Close(true);
        await action;

        Assert.Empty(deleted);
        Assert.Equal(2, asked.Count);
        Assert.Equal([("'boss' not deleted", Refused)], notifications.Messages.Select(m => (m.Summary, m.Detail)));
    }

    [Fact]
    public async Task ZA1210_a_password_whose_access_goes_while_its_panel_is_open_is_not_set_and_the_panel_closes()
    {
        var (access, asked) = AllowedThenRefused(nameof(IBackOfficeAccessService.CanEditUserAsync));
        await using var site = await PanelSite.CreateAsync(access);
        var target = new User { Id = Guid.NewGuid(), UserName = "amara" };
        var menu = new ChangePasswordContextMenu(access, site.Services.GetRequiredService<AuthenticationStateProvider>(),
            site.Notifications, site.Services.GetRequiredService<IServiceScopeFactory>(), new AppState(), Text);

        // Allowed when the panel opened (the menu's check)
        var action = site.Renderer.Dispatcher.InvokeAsync(() => menu.ContextMenuAction(
            TreeContextMenuSource.ArgsFor(target, target.UserName, 0, 0), new MenuItemEventArgs(),
            site.Services.GetRequiredService<NavigationManager>(), new ContextMenuService(null),
            site.Services.GetRequiredService<IModalService>()));
        var box = await PanelSite.WaitForAsync(() => site.Renderer.Elements().FirstOrDefault(e => e.Name == "input" && e["name"] == "Password"));
        Assert.Single(asked);

        // X is made an administrator while it is open; the editor types a password and saves. Without the check at the
        // write the panel would reset it (the UserManager it would ask for is not even there)
        await site.Renderer.RaiseAsync(box!, "onchange", new ChangeEventArgs { Value = "N3w-password!" });
        var form = site.Renderer.Elements().Single(e => e.Name == "form");
        await site.Renderer.RaiseAsync(form, "onsubmit", EventArgs.Empty);
        // Bounded: without the check at the write the panel fails and its menu waits for it for ever
        await action.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(2, asked.Count);
        Assert.Equal([("Password not updated", Refused)], site.Notifications.Messages.Select(m => (m.Summary, m.Detail)));
        Assert.DoesNotContain(site.Renderer.Elements(), e => e.Name == "form");
    }

    // ---- ZA-1212: Delete only on a role the user may delete ----

    [Fact]
    public void ZA1212_delete_is_offered_on_a_role_the_signed_in_user_is_in_or_to_an_administrator_only()
    {
        var access = new BackOfficeAccessService(null!, null!, null!, null!, null!);
        var editorRole = TreeContextMenuSource.ArgsFor(UsersSectionTree.RoleNode(new Role { Name = "Editor" }), "Editor", 0, 0);
        var clientsRole = TreeContextMenuSource.ArgsFor(UsersSectionTree.RoleNode(new Role { Name = "Clients" }), "Clients", 0, 0);

        var editor = new DeleteRoleContextMenu(null!, access, new SignedIn(Guid.NewGuid(), "Editor"), null!, null!, null!, Text);
        var administrator = new DeleteRoleContextMenu(null!, access,
            new SignedIn(Guid.NewGuid(), Constants.Roles.AdminRoleName), null!, null!, null!, Text);

        // A role the editor is not in: the action always refused it ("You can only change roles you are in")
        Assert.True(editor.CanShowContextMenu(editorRole));
        Assert.False(editor.CanShowContextMenu(clientsRole));
        Assert.True(administrator.CanShowContextMenu(clientsRole));
        // Never on Admin, for anyone
        Assert.False(administrator.CanShowContextMenu(
            TreeContextMenuSource.ArgsFor(UsersSectionTree.RoleNode(new Role { Name = Constants.Roles.AdminRoleName }), null, 0, 0)));
    }

    // ---- ZA-1211: the users list drops a role no longer at its address ----

    [Fact]
    public async Task ZA1211_a_role_read_that_ends_after_another_role_was_opened_is_not_shown()
    {
        using var site = new ListSite();
        var alpha = site.AddRole("Alpha", users: 3);
        var beta = site.AddRole("Beta", users: 2);
        var alphaRead = site.HoldRole(alpha.Id);

        // Alpha opened, its read slow; Beta opened from the tree in the same page meanwhile
        var list = site.Context.Render<UsersList>(p => p.Add(x => x.RoleId, alpha.Id));
        list.Render(p => p.Add(x => x.RoleId, beta.Id));
        list.WaitForAssertion(() => Assert.Equal("Beta", list.Find("h1").TextContent.Trim()));
        list.WaitForAssertion(() => Assert.Equal(2, Rows(list).Count));

        // Alpha's read ends last: it is dropped, Beta stays, and Alpha's users are never asked for
        alphaRead.SetResult();
        await Task.Delay(200, Xunit.TestContext.Current.CancellationToken);
        await list.InvokeAsync(() => { });
        Assert.Equal("Beta", list.Find("h1").TextContent.Trim());
        Assert.Equal(2, Rows(list).Count);
        Assert.DoesNotContain("Alpha", site.QueriedRoles);
    }

    // ---- ZA-1213: a change keeps the pages Show more added ----

    [Fact]
    public async Task ZA1213_a_change_made_anywhere_keeps_the_users_show_more_added()
    {
        using var site = new ListSite();
        var role = site.AddRole("Editor", users: 120);
        var list = site.Context.Render<UsersList>(p => p.Add(x => x.RoleId, role.Id));
        list.WaitForAssertion(() => Assert.Equal(UsersList.PageSize, Rows(list).Count));

        list.Find(".zauber-list-more button").Click();
        list.WaitForAssertion(() => Assert.Equal(2 * UsersList.PageSize, Rows(list).Count));

        // A user saved anywhere: the list loads again, every page shown, in one query
        var queries = site.Queries.Count;
        await list.InvokeAsync(() => site.Context.Services.GetRequiredService<AppState>().NotifyUserChanged(null, "someone"));
        list.WaitForAssertion(() => Assert.True(site.Queries.Count > queries));
        list.WaitForAssertion(() => Assert.Equal(2 * UsersList.PageSize, Rows(list).Count));
        Assert.Contains(site.Queries.Skip(queries), q => q is { PageIndex: 1, AmountPerPage: 2 * UsersList.PageSize });
        // The rows in their order, the third page still to show
        Assert.Equal(site.UsersOf(role).Take(2 * UsersList.PageSize).Select(u => u.UserName),
            Rows(list).Select(r => r.QuerySelector(".zauber-list-name")!.TextContent.Trim()));
        Assert.Contains("20", list.Find(".zauber-list-more button").TextContent, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1, 1, 50, 1, 50, 0)]
    [InlineData(1, 3, 50, 1, 150, 0)]
    [InlineData(3, 4, 50, 2, 100, 0)]
    [InlineData(2, 3, 50, 1, 150, 50)]
    [InlineData(5, 5, 20, 5, 20, 0)]
    [InlineData(4, 6, 10, 2, 30, 0)]
    [InlineData(6, 7, 10, 2, 40, 10)]
    public void ZA1213_pages_shown_are_read_in_one_query_of_whole_pages(int first, int last, int size, int pageIndex,
        int amount, int skip) =>
        Assert.Equal((pageIndex, amount, skip), ListPages.PagesQuery(first, last, size));

    [Theory]
    [InlineData(0, 20, 20)]
    [InlineData(20, 20, 20)]
    [InlineData(39, 20, 40)]
    [InlineData(40, 20, 40)]
    [InlineData(41, 20, 60)]
    public void ZA1217_a_reload_reads_the_whole_pages_of_the_rows_shown(int shown, int size, int take) =>
        Assert.Equal(take, ListPages.ReloadTake(shown, size));

    private static IReadOnlyList<IElement> Rows(IRenderedComponent<UsersList> list) => list.FindAll(".zauber-list-stack li");

    /// <summary>An access service whose <paramref name="check"/> allows the first time and refuses after.</summary>
    private static (IBackOfficeAccessService Access, List<string> Asked) AllowedThenRefused(string check)
    {
        var asked = new List<string>();
        var access = Fake<IBackOfficeAccessService>.Create((method, _) =>
        {
            Assert.Equal(check, method.Name);
            lock (asked)
            {
                asked.Add(method.Name);
                return Task.FromResult(asked.Count == 1 ? BackOfficeAccessResult.Allow : BackOfficeAccessResult.Deny(Refused));
            }
        });
        return (access, asked);
    }

    /// <summary>A user signed in, not as an administrator unless given that role.</summary>
    private sealed class SignedIn(Guid userId, params string[] roles) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(
                roles.Select(role => new Claim(ClaimTypes.Role, role))
                    .Append(new Claim(ClaimTypes.Name, "editor"))
                    .Append(new Claim(ClaimTypes.NameIdentifier, userId.ToString())), "Test"))));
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

    /// <summary>The admin's side panel host, for the Change password panel.</summary>
    private sealed class PanelSite : IAsyncDisposable
    {
        private readonly ServiceProvider _provider;

        private PanelSite(ServiceProvider provider)
        {
            _provider = provider;
            Renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        }

        public InteractiveRenderer Renderer { get; }
        public IServiceProvider Services => _provider;
        public NotificationService Notifications => _provider.GetRequiredService<NotificationService>();

        public static async Task<PanelSite> CreateAsync(IBackOfficeAccessService access)
        {
            var provider = AdminRenderer.CreateServices(services =>
            {
                services.AddRadzenComponents();
                services.AddSingleton<NotificationService>();
                services.AddSingleton(access);
                services.AddSingleton<AuthenticationStateProvider>(new SignedIn(Guid.NewGuid()));
                services.AddSingleton<IJSRuntime, NoScripts>();
                services.AddSingleton<NavigationManager, LockableNavigationManager>();
                services.AddSingleton<IModalService, ModalService>();
                services.AddSingleton<IUnsavedChangesPrompt>(new UnsavedChangesTests.FakePrompt(true, false));
                services.AddSingleton<Microsoft.AspNetCore.Components.Web.IErrorBoundaryLogger, FailingErrorBoundaryLogger>();
            });
            var site = new PanelSite(provider);
            await site.Renderer.RenderAsync<CascadingBlazoredModal>();
            return site;
        }

        public static async Task<T?> WaitForAsync<T>(Func<T?> read) where T : class
        {
            for (var i = 0; i < 100 && read() == null; i++)
            {
                await Task.Delay(20, Xunit.TestContext.Current.CancellationToken);
            }

            return read();
        }

        public async ValueTask DisposeAsync()
        {
            Assert.Empty(Renderer.Errors);
            await Renderer.DisposeAsync();
            await _provider.DisposeAsync();
        }
    }

    // A panel's content that throws is caught by the panel's boundary: here, a test failure
    private sealed class FailingErrorBoundaryLogger : Microsoft.AspNetCore.Components.Web.IErrorBoundaryLogger
    {
        public ValueTask LogErrorAsync(Exception exception) => throw new InvalidOperationException("The panel failed", exception);
    }

    /// <summary>The users list over roles and users the test makes, whose role reads can be held.</summary>
    private sealed class ListSite : IDisposable
    {
        private readonly List<Role> _roles = [];
        private readonly Dictionary<Guid, List<User>> _users = [];
        private readonly Dictionary<Guid, TaskCompletionSource> _held = [];

        public ListSite()
        {
            Context.Services.AddSingleton(Fake<IBackOfficeAccessService>.Create((method, _) => method.Name switch
            {
                nameof(IBackOfficeAccessService.CanEditRoleAsync) => Task.FromResult(BackOfficeAccessResult.Allow),
                nameof(IBackOfficeAccessService.CanGiveRole) => true,
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));
            AdminRenderer.AddActionsMenuServices(Context.Services);
            Context.Services.AddSingleton(Fake<IMembershipService>.Create((method, args) => method.Name switch
            {
                nameof(IMembershipService.GetRoleAsync) => GetRoleAsync(((GetRoleParameters)args![0]!).Id),
                nameof(IMembershipService.QueryUsersAsync) => Task.FromResult(Query((QueryUsersParameters)args![0]!)),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));
        }

        public AdminTestContext Context { get; } = new();
        public List<QueryUsersParameters> Queries { get; } = [];
        public List<string> QueriedRoles { get; } = [];

        public Role AddRole(string name, int users)
        {
            var role = new Role { Id = Guid.NewGuid(), Name = name };
            _roles.Add(role);
            _users[role.Id] = Enumerable.Range(1, users)
                .Select(i => new User { Id = Guid.NewGuid(), UserName = $"{name} user {i:000}", Email = $"{name.ToLowerInvariant()}{i}@example.test" })
                .ToList();
            return role;
        }

        public IReadOnlyList<User> UsersOf(Role role) => _users[role.Id];

        public TaskCompletionSource HoldRole(Guid roleId) =>
            _held[roleId] = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        private async Task<Role?> GetRoleAsync(Guid? id)
        {
            if (id is { } roleId && _held.Remove(roleId, out var hold))
            {
                await hold.Task;
            }

            return _roles.FirstOrDefault(r => r.Id == id);
        }

        private PaginatedList<User> Query(QueryUsersParameters parameters)
        {
            lock (Queries)
            {
                Queries.Add(parameters);
                QueriedRoles.AddRange(parameters.Roles);
            }

            var role = _roles.Single(r => parameters.Roles.Contains(r.Name!));
            var users = _users[role.Id];
            return new PaginatedList<User>
            {
                Items = users.Skip((parameters.PageIndex - 1) * parameters.AmountPerPage).Take(parameters.AmountPerPage).ToList(),
                TotalItems = users.Count,
                PageIndex = parameters.PageIndex
            };
        }

        public void Dispose() => Context.Dispose();
    }
}
