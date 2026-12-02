using System.Reflection;
using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using ZauberCMS.Components.Admin.ContentSection;
using ZauberCMS.Components.Admin.MediaSection;
using ZauberCMS.Components.Admin.MediaSection.Dialogs;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared;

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
}
