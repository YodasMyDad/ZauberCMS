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
/// The P7 review's Users findings (lane p7f): the D68 check asked again at the write (ZA-1210) and Delete offered on a
/// role the user can never delete (ZA-1212).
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
}
