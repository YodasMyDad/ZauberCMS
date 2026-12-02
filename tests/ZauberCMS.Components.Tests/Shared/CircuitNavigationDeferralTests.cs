using System.Reflection;
using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using ZauberCMS.Components.Admin.ContentSection;
using ZauberCMS.Components.Admin.MediaSection;
using ZauberCMS.Components.Admin.MediaSection.Dialogs;
using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Components.Admin.UsersSection;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Membership.Parameters;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Sections.Models;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Shared;

/// <summary>
/// Regression tests for ZA-1351: out-of-band <see cref="AppState"/> delete navigations must not call
/// <see cref="NavigationManager.NavigateTo(string, NavigationOptions)"/> while a circuit is disconnected, closed, or
/// after the page component has been disposed.
/// </summary>
public class CircuitNavigationDeferralTests
{
    [Fact]
    public async Task ZA1351_out_of_band_delete_defers_while_disconnected_and_runs_latest_on_reconnect()
    {
        var circuitState = new CircuitConnectionState();
        var handler = new CircuitConnectionHandler(circuitState);
        var navigation = new ThrowingWhenDisconnectedNavigationManager(circuitState);
        using var unsaved = new UnsavedChangesNavigation(navigation, new NoJs(), circuitState);
        var owner = new object();

        await handler.OnConnectionDownAsync(null!, CancellationToken.None);

        // Must NOT call NavigateTo immediately (which would throw TaskCanceledException on RemoteNavigationManager)
        await unsaved.NavigateOutOfBandWithoutAskingAsync("/admin/content/updatecontent/11111111-1111-1111-1111-111111111111", owner);
        await unsaved.NavigateOutOfBandWithoutAskingAsync("/admin/content", owner);

        Assert.Empty(navigation.Navigated);

        // Reconnect: executes only the latest deferred navigation
        await handler.OnConnectionUpAsync(null!, CancellationToken.None);

        Assert.Equal(["https://localhost/admin/content"], navigation.Navigated);
    }

    [Fact]
    public async Task ZA1351_deferred_navigation_is_dropped_when_circuit_closes()
    {
        var circuitState = new CircuitConnectionState();
        var handler = new CircuitConnectionHandler(circuitState);
        var navigation = new ThrowingWhenDisconnectedNavigationManager(circuitState);
        using var unsaved = new UnsavedChangesNavigation(navigation, new NoJs(), circuitState);
        var owner = new object();

        await handler.OnConnectionDownAsync(null!, CancellationToken.None);
        await unsaved.NavigateOutOfBandWithoutAskingAsync("/admin/content", owner);
        await handler.OnCircuitClosedAsync(null!, CancellationToken.None);

        // Even if OnConnectionUpAsync were called after close, a closed circuit never navigates
        await handler.OnConnectionUpAsync(null!, CancellationToken.None);
        await unsaved.NavigateOutOfBandWithoutAskingAsync("/admin/media", owner);

        Assert.Empty(navigation.Navigated);
    }

    [Fact]
    public async Task ZA1351_deferred_navigation_is_dropped_when_owner_disposes_before_reconnect()
    {
        var circuitState = new CircuitConnectionState();
        var handler = new CircuitConnectionHandler(circuitState);
        var navigation = new ThrowingWhenDisconnectedNavigationManager(circuitState);
        using var unsaved = new UnsavedChangesNavigation(navigation, new NoJs(), circuitState);
        var owner = new object();

        await handler.OnConnectionDownAsync(null!, CancellationToken.None);
        await unsaved.NavigateOutOfBandWithoutAskingAsync("/admin/content", owner);

        // Component disposes before the circuit reconnects
        unsaved.CancelPendingNavigation(owner);
        await handler.OnConnectionUpAsync(null!, CancellationToken.None);

        Assert.Empty(navigation.Navigated);
    }

    [Fact]
    public async Task ZA1351_navigation_TaskCanceledException_in_disconnect_race_defers_until_reconnect()
    {
        var circuitState = new CircuitConnectionState();
        var handler = new CircuitConnectionHandler(circuitState);
        var navigation = new RaceThrowingNavigationManager();
        using var unsaved = new UnsavedChangesNavigation(navigation, new NoJs(), circuitState);
        var owner = new object();

        // Simulate the narrow window where RemoteNavigationManager throws TaskCanceledException before OnConnectionDownAsync fires
        navigation.ThrowNext = true;
        await unsaved.NavigateOutOfBandWithoutAskingAsync("/admin/content", owner);
        Assert.Empty(navigation.Navigated);

        // Reconnect succeeds and replays the deferred navigation
        navigation.ThrowNext = false;
        await handler.OnConnectionDownAsync(null!, CancellationToken.None);
        await handler.OnConnectionUpAsync(null!, CancellationToken.None);

        Assert.Equal(["https://localhost/admin/content"], navigation.Navigated);
    }

    [Fact]
    public async Task ZA1351_UpdateMedia_disposed_while_awaiting_delete_does_not_navigate()
    {
        var mediaId = Guid.NewGuid();
        var lookupStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseLookup = new TaskCompletionSource<Media?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var mediaService = MediaServiceStub.Create(id =>
        {
            if (id == mediaId)
            {
                lookupStarted.TrySetResult();
                return releaseLookup.Task;
            }

            return Task.FromResult<Media?>(null);
        });

        using var ctx = new AdminTestContext();
        ctx.ComponentFactories.AddStub<UpdateMediaForm>();
        var circuitState = new CircuitConnectionState();
        var navigation = new ThrowingWhenDisconnectedNavigationManager(circuitState);
        var appState = new AppState();
        ctx.Services.AddSingleton<NavigationManager>(navigation);
        ctx.Services.AddSingleton(appState);
        ctx.Services.AddSingleton(mediaService);
        ctx.Services.AddSingleton(circuitState);
        ctx.Services.AddSingleton(sp => new UnsavedChangesNavigation(
            sp.GetRequiredService<NavigationManager>(),
            sp.GetRequiredService<IJSRuntime>(),
            sp.GetRequiredService<CircuitConnectionState>()));

        var cut = ctx.Render<UpdateMedia>(p => p.Add(x => x.MediaId, mediaId));

        // Fire an out-of-band delete: HandleMediaDeleted begins awaiting MediaService.GetMediaAsync
        var notifyTask = appState.NotifyMediaDeleted(new Media { Id = mediaId }, "someone");
        await lookupStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);

        // Dispose UpdateMedia while its await is still in flight
        await ctx.DisposeComponentsAsync();

        // Complete the lookup as deleted; the disposed component must NOT navigate
        releaseLookup.SetResult(null);
        await notifyTask.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);

        Assert.Empty(navigation.Navigated);
    }

    [Fact]
    public async Task ZA1351_EditContent_defers_delete_navigation_while_disconnected_and_drops_on_dispose()
    {
        var contentId = Guid.NewGuid();
        var deleted = false;
        var contentService = ContentServiceStub.Create(id =>
            Task.FromResult<Content?>(id == contentId && !deleted
                ? new Content { Id = contentId, Name = "Page", Path = [contentId] }
                : null));

        using var ctx = new AdminTestContext();
        ctx.ComponentFactories.AddStub<ContentEditor>();
        var circuitState = new CircuitConnectionState();
        var handler = new CircuitConnectionHandler(circuitState);
        var navigation = new ThrowingWhenDisconnectedNavigationManager(circuitState);
        var appState = new AppState();
        ctx.Services.AddSingleton<NavigationManager>(navigation);
        ctx.Services.AddSingleton(appState);
        ctx.Services.AddSingleton(contentService);
        ctx.Services.AddSingleton<AuthenticationStateProvider>(new SignedInAuthProvider("admin"));
        ctx.Services.AddSingleton(sp => new ExtensionManager(sp));
        ctx.Services.AddSingleton(circuitState);
        ctx.Services.AddSingleton(sp => new UnsavedChangesNavigation(
            sp.GetRequiredService<NavigationManager>(),
            sp.GetRequiredService<IJSRuntime>(),
            sp.GetRequiredService<CircuitConnectionState>()));

        var cut = ctx.Render<EditContent>(p => p.Add(x => x.ContentId, contentId));

        // Disconnect circuit, then delete content out-of-band: must defer, not call NavigateTo (which would throw)
        await handler.OnConnectionDownAsync(null!, CancellationToken.None);
        deleted = true;
        await appState.NotifyContentDeleted(new Content { Id = contentId }, "someone");
        Assert.Empty(navigation.Navigated);

        // Reconnect while component is still alive: deferred navigation executes
        await handler.OnConnectionUpAsync(null!, CancellationToken.None);
        Assert.Equal(["https://localhost/admin/content"], navigation.Navigated);

        // Disconnect again, fire another delete, then dispose component before reconnect: must drop pending navigation
        navigation.Navigated.Clear();
        await handler.OnConnectionDownAsync(null!, CancellationToken.None);
        await appState.NotifyContentDeleted(new Content { Id = contentId }, "someone");
        await ctx.DisposeComponentsAsync();
        await handler.OnConnectionUpAsync(null!, CancellationToken.None);
        Assert.Empty(navigation.Navigated);
    }

    [Fact]
    public async Task ZA1490_UsersList_defers_role_delete_navigation_while_disconnected_and_drops_on_dispose()
    {
        var roleId = Guid.NewGuid();
        var deleted = false;
        var membershipService = MembershipServiceStub.Create(
            onGetRole: id => Task.FromResult<Role?>(id == roleId && !deleted
                ? new Role { Id = roleId, Name = "Editors" }
                : null),
            onQueryUsers: () => Task.FromResult(new PaginatedList<User>()));
        var logger = new RecordingLogger<UsersList>();

        using var ctx = new AdminTestContext();
        ctx.ComponentFactories.AddStub<EntityActionsMenu>();
        var circuitState = new CircuitConnectionState();
        var handler = new CircuitConnectionHandler(circuitState);
        var navigation = new ThrowingWhenDisconnectedNavigationManager(circuitState);
        var appState = new AppState();
        ctx.Services.AddSingleton<NavigationManager>(navigation);
        ctx.Services.AddSingleton(appState);
        ctx.Services.AddSingleton(membershipService);
        ctx.Services.AddSingleton<IBackOfficeAccessService>(new AllowEditRoleAccessService());
        ctx.Services.AddSingleton<AuthenticationStateProvider>(new SignedInAuthProvider("admin"));
        ctx.Services.AddSingleton<ILogger<UsersList>>(logger);
        ctx.Services.AddSingleton(circuitState);
        ctx.Services.AddSingleton(sp => new UnsavedChangesNavigation(
            sp.GetRequiredService<NavigationManager>(),
            sp.GetRequiredService<IJSRuntime>(),
            sp.GetRequiredService<CircuitConnectionState>()));

        var cut = ctx.Render<UsersList>(p => p.Add(x => x.RoleId, roleId));

        // Disconnect circuit, then delete the open role out-of-band: must defer without calling NavigateTo or logging errors
        await handler.OnConnectionDownAsync(null!, CancellationToken.None);
        deleted = true;
        await appState.NotifyUserChanged(null, "someone");

        // Wait briefly for the fire-and-forget InvokeAsync continuation in HandleUsersChanged to settle
        await cut.InvokeAsync(() => Task.CompletedTask);
        Assert.Empty(navigation.Navigated);
        Assert.Empty(logger.Errors);

        // Reconnect while UsersList is alive: deferred navigation to /admin/users executes
        await handler.OnConnectionUpAsync(null!, CancellationToken.None);
        Assert.Equal(["https://localhost/admin/users"], navigation.Navigated);

        // Now render a second UsersList, disconnect, delete role, dispose before reconnect: pending navigation is dropped
        navigation.Navigated.Clear();
        deleted = false;
        var cut2 = ctx.Render<UsersList>(p => p.Add(x => x.RoleId, roleId));
        await handler.OnConnectionDownAsync(null!, CancellationToken.None);
        deleted = true;
        await appState.NotifyUserChanged(null, "someone");
        await cut2.InvokeAsync(() => Task.CompletedTask);
        await ctx.DisposeComponentsAsync();
        await handler.OnConnectionUpAsync(null!, CancellationToken.None);
        Assert.Empty(navigation.Navigated);
        Assert.Empty(logger.Errors);
    }

    [Fact]
    public async Task ZA1492_reconnect_completing_during_NavigateTo_throw_does_not_strand_pending_navigation()
    {
        var circuitState = new CircuitConnectionState();
        var handler = new CircuitConnectionHandler(circuitState);
        var navigation = new ReconnectingDuringThrowNavigationManager(handler);
        using var unsaved = new UnsavedChangesNavigation(navigation, new NoJs(), circuitState);
        var owner = new object();

        // Simulate a brief disconnect+reconnect that completes BEFORE NavigateTo's TaskCanceledException catch runs
        await unsaved.NavigateOutOfBandWithoutAskingAsync("/admin/content", owner);

        Assert.True(circuitState.IsConnected);
        Assert.Equal(["https://localhost/admin/content"], navigation.Navigated);
    }

    [Fact]
    public async Task ZA1492_disconnect_during_ConnectionUp_preserves_pending_navigation_for_next_reconnect()
    {
        var circuitState = new CircuitConnectionState();
        var handler = new CircuitConnectionHandler(circuitState);
        var navigation = new ThrowingWhenDisconnectedNavigationManager(circuitState);

        // Register a listener ahead of UnsavedChangesNavigation that disconnects the circuit again on the first reconnect
        var dropOnce = true;
        circuitState.ConnectionUp += () =>
        {
            if (dropOnce)
            {
                dropOnce = false;
                circuitState.OnConnectionDown();
            }

            return Task.CompletedTask;
        };

        using var unsaved = new UnsavedChangesNavigation(navigation, new NoJs(), circuitState);
        var owner = new object();

        await handler.OnConnectionDownAsync(null!, CancellationToken.None);
        await unsaved.NavigateOutOfBandWithoutAskingAsync("/admin/content", owner);

        // First reconnect immediately drops again before UnsavedChangesNavigation drains: pending MUST be preserved
        await handler.OnConnectionUpAsync(null!, CancellationToken.None);
        Assert.Empty(navigation.Navigated);

        // Second reconnect succeeds and replays the preserved navigation
        await handler.OnConnectionUpAsync(null!, CancellationToken.None);
        Assert.Equal(["https://localhost/admin/content"], navigation.Navigated);
    }

    [Fact]
    public async Task ZA1492_owner_cancelled_during_forceLoad_does_not_navigate()
    {
        var circuitState = new CircuitConnectionState();
        var navigation = new ThrowingWhenDisconnectedNavigationManager(circuitState);
        var js = new BlockingJsRuntime();
        using var unsaved = new UnsavedChangesNavigation(navigation, js, circuitState);
        var owner = new object();

        var navTask = unsaved.NavigateOutOfBandWithoutAskingAsync("/admin/users", owner, forceLoad: true);
        await js.ImportStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);

        // Owner disposes while TellBrowserAsync() is awaiting JS
        unsaved.CancelPendingNavigation(owner);
        js.ReleaseImport.SetResult(null!);
        await navTask.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);

        Assert.Empty(navigation.Navigated);
        Assert.False(unsaved.LetsThrough("https://localhost/admin/users"));
    }

    [Fact]
    public async Task ZA1492_concurrent_defer_and_reconnect_never_loses_navigation_and_close_clears_pending()
    {
        for (var i = 0; i < 100; i++)
        {
            var circuitState = new CircuitConnectionState();
            var handler = new CircuitConnectionHandler(circuitState);
            var navigation = new ThrowingWhenDisconnectedNavigationManager(circuitState);
            using var unsaved = new UnsavedChangesNavigation(navigation, new NoJs(), circuitState);
            var owner = new object();

            await handler.OnConnectionDownAsync(null!, CancellationToken.None);

            var ct = Xunit.TestContext.Current.CancellationToken;
            var gate = new ManualResetEventSlim(false);
            var t1 = Task.Run(async () =>
            {
                gate.Wait(ct);
                await unsaved.NavigateOutOfBandWithoutAskingAsync("/admin/content", owner);
            }, ct);
            var t2 = Task.Run(async () =>
            {
                gate.Wait(ct);
                await handler.OnConnectionUpAsync(null!, ct);
            }, ct);
            gate.Set();
            await Task.WhenAll(t1, t2);

            Assert.True(circuitState.IsConnected);
            Assert.Equal(["https://localhost/admin/content"], navigation.Navigated);
        }

        // Circuit close racing with defer leaves no pending navigation retained
        var closeState = new CircuitConnectionState();
        var closeHandler = new CircuitConnectionHandler(closeState);
        var closeNav = new ThrowingWhenDisconnectedNavigationManager(closeState);
        using var closeUnsaved = new UnsavedChangesNavigation(closeNav, new NoJs(), closeState);
        var closeOwner = new object();
        var closeCt = Xunit.TestContext.Current.CancellationToken;
        await closeHandler.OnConnectionDownAsync(null!, closeCt);

        var closeGate = new ManualResetEventSlim(false);
        var deferTask = Task.Run(async () =>
        {
            closeGate.Wait(closeCt);
            await closeUnsaved.NavigateOutOfBandWithoutAskingAsync("/admin/content", closeOwner);
        }, closeCt);
        var closeTask = Task.Run(async () =>
        {
            closeGate.Wait(closeCt);
            await closeHandler.OnCircuitClosedAsync(null!, closeCt);
        }, closeCt);
        closeGate.Set();
        await Task.WhenAll(deferTask, closeTask);

        Assert.True(closeState.IsClosed);
        Assert.Empty(closeNav.Navigated);
        var pendingField = typeof(UnsavedChangesNavigation).GetField("_pending", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.Null(pendingField?.GetValue(closeUnsaved));
    }

    private sealed class SignedInAuthProvider(string name) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(new ClaimsPrincipal(
                new ClaimsIdentity([new Claim(ClaimTypes.Name, name)], "Test"))));
    }

    private sealed class ThrowingWhenDisconnectedNavigationManager : NavigationManager
    {
        private readonly CircuitConnectionState _circuitState;

        public ThrowingWhenDisconnectedNavigationManager(CircuitConnectionState circuitState)
        {
            _circuitState = circuitState;
            Initialize("https://localhost/", "https://localhost/admin/content");
        }

        public List<string> Navigated { get; } = [];

        protected override void NavigateToCore(string uri, NavigationOptions options)
        {
            if (!_circuitState.IsConnected)
            {
                throw new TaskCanceledException("Simulated RemoteNavigationManager failure on disconnected circuit");
            }

            Navigated.Add(ToAbsoluteUri(uri).AbsoluteUri);
        }
    }

    private sealed class RaceThrowingNavigationManager : NavigationManager
    {
        public RaceThrowingNavigationManager() => Initialize("https://localhost/", "https://localhost/admin/content");
        public bool ThrowNext { get; set; }
        public List<string> Navigated { get; } = [];

        protected override void NavigateToCore(string uri, NavigationOptions options)
        {
            if (ThrowNext)
            {
                throw new TaskCanceledException("Simulated RemoteNavigationManager disconnect race");
            }

            Navigated.Add(ToAbsoluteUri(uri).AbsoluteUri);
        }
    }

    private sealed class NoJs : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => default;
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => default;
    }

    public class MediaServiceStub : DispatchProxy
    {
        private Func<Guid, Task<Media?>> _onGet = _ => Task.FromResult<Media?>(null);

        public static IMediaService Create(Func<Guid, Task<Media?>> onGet)
        {
            var proxy = Create<IMediaService, MediaServiceStub>();
            ((MediaServiceStub)(object)proxy)._onGet = onGet;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == nameof(IMediaService.GetMediaAsync) && args?[0] is GetMediaParameters p)
            {
                return _onGet(p.Id ?? Guid.Empty);
            }

            throw new NotSupportedException($"Unexpected IMediaService call: {targetMethod?.Name}");
        }
    }

    public class ContentServiceStub : DispatchProxy
    {
        private Func<Guid, Task<Content?>> _onGet = _ => Task.FromResult<Content?>(null);

        public static IContentService Create(Func<Guid, Task<Content?>> onGet)
        {
            var proxy = Create<IContentService, ContentServiceStub>();
            ((ContentServiceStub)(object)proxy)._onGet = onGet;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == nameof(IContentService.GetContentAsync) && args?[0] is GetContentParameters p)
            {
                return _onGet(p.Id ?? Guid.Empty);
            }

            throw new NotSupportedException($"Unexpected IContentService call: {targetMethod?.Name}");
        }
    }

    public class MembershipServiceStub : DispatchProxy
    {
        private Func<Guid, Task<Role?>> _onGetRole = _ => Task.FromResult<Role?>(null);
        private Func<Task<PaginatedList<User>>> _onQueryUsers = () => Task.FromResult(new PaginatedList<User>());

        public static IMembershipService Create(Func<Guid, Task<Role?>> onGetRole, Func<Task<PaginatedList<User>>> onQueryUsers)
        {
            var proxy = Create<IMembershipService, MembershipServiceStub>();
            var stub = (MembershipServiceStub)(object)proxy;
            stub._onGetRole = onGetRole;
            stub._onQueryUsers = onQueryUsers;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == nameof(IMembershipService.GetRoleAsync) && args?[0] is GetRoleParameters p)
            {
                return _onGetRole(p.Id ?? Guid.Empty);
            }

            if (targetMethod?.Name == nameof(IMembershipService.QueryUsersAsync))
            {
                return _onQueryUsers();
            }

            throw new NotSupportedException($"Unexpected IMembershipService call: {targetMethod?.Name}");
        }
    }

    private sealed class AllowEditRoleAccessService : IBackOfficeAccessService
    {
        public IReadOnlyList<ISection> GetAllSections() => [];
        public Task<IReadOnlyList<ISection>> GetSectionsAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ISection>>([]);
        public Task<bool> CanOpenSectionAsync(ClaimsPrincipal user, string sectionAlias, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public ISection? GetSectionForPath(string? path) => null;
        public bool CanGiveRole(ClaimsPrincipal editor, string? roleName) => true;
        public Task<BackOfficeAccessResult> CanEditUserAsync(ClaimsPrincipal editor, Guid userId, CancellationToken cancellationToken = default) => Task.FromResult(BackOfficeAccessResult.Allow);
        public Task<BackOfficeAccessResult> CanSetUserRolesAsync(ClaimsPrincipal editor, Guid userId, IEnumerable<string> roleNames, CancellationToken cancellationToken = default) => Task.FromResult(BackOfficeAccessResult.Allow);
        public Task<BackOfficeAccessResult> CanEditRoleAsync(ClaimsPrincipal editor, Guid roleId, CancellationToken cancellationToken = default) => Task.FromResult(BackOfficeAccessResult.Allow);
        public Task<BackOfficeAccessResult> CanSaveRoleAsync(ClaimsPrincipal editor, Role role, CancellationToken cancellationToken = default) => Task.FromResult(BackOfficeAccessResult.Allow);
        public Task<BackOfficeAccessResult> CanDeleteRoleAsync(ClaimsPrincipal editor, Guid roleId, CancellationToken cancellationToken = default) => Task.FromResult(BackOfficeAccessResult.Allow);
    }

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public List<string> Errors { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel >= LogLevel.Error)
            {
                Errors.Add(formatter(state, exception));
            }
        }
    }

    private sealed class ReconnectingDuringThrowNavigationManager : NavigationManager
    {
        private readonly CircuitConnectionHandler _handler;
        private bool _threwOnce;

        public ReconnectingDuringThrowNavigationManager(CircuitConnectionHandler handler)
        {
            _handler = handler;
            Initialize("https://localhost/", "https://localhost/admin/content");
        }

        public List<string> Navigated { get; } = [];

        protected override void NavigateToCore(string uri, NavigationOptions options)
        {
            if (!_threwOnce)
            {
                _threwOnce = true;
                _handler.OnConnectionDownAsync(null!, CancellationToken.None).GetAwaiter().GetResult();
                _handler.OnConnectionUpAsync(null!, CancellationToken.None).GetAwaiter().GetResult();
                throw new TaskCanceledException("Simulated disconnect+reconnect completing while NavigateTo threw");
            }

            Navigated.Add(ToAbsoluteUri(uri).AbsoluteUri);
        }
    }

    private sealed class BlockingJsRuntime : IJSRuntime
    {
        public TaskCompletionSource ImportStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<IJSObjectReference> ReleaseImport { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
            InvokeAsync<TValue>(identifier, CancellationToken.None, args);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
        {
            if (identifier == "import" && typeof(TValue) == typeof(IJSObjectReference))
            {
                ImportStarted.TrySetResult();
                return new ValueTask<TValue>((Task<TValue>)(object)ReleaseImport.Task);
            }

            return default;
        }
    }
}
