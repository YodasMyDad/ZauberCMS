using Blazored.Modal;
using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Radzen;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Shared;

namespace ZauberCMS.Components.Tests.Shared;

/// <summary>
/// ZA-317: unsaved changes were dropped without a question when a side panel was closed or the page was left.
/// An <see cref="UnsavedChangesGuard"/> asks "Discard changes?" (<see cref="IUnsavedChangesPrompt"/>) first: the
/// panel's close button, Escape and a click beside it go through <see cref="BlazoredModalInstance.RequestCloseAsync"/>,
/// and a navigation through the guard's navigation lock.
/// </summary>
public class UnsavedChangesTests
{
    [Fact]
    public async Task ZA317_closing_a_panel_with_unsaved_changes_asks_and_stay_keeps_it_open()
    {
        await using var site = await Site.CreateAsync(answer: false);
        var panel = await site.OpenPanelAsync(hasChanges: true);

        await site.ClickCloseButtonAsync();

        Assert.Equal(1, site.Prompt.Asked);
        Assert.False(panel.Result.IsCompleted);
        Assert.Contains(site.Renderer.Elements(), e => e["class"] == "bm-close");
    }

    [Fact]
    public async Task ZA317_discard_changes_closes_the_panel_as_cancelled()
    {
        await using var site = await Site.CreateAsync(answer: true);
        var panel = await site.OpenPanelAsync(hasChanges: true);

        await site.ClickCloseButtonAsync();

        Assert.Equal(1, site.Prompt.Asked);
        Assert.True((await panel.Result.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)).Cancelled);
    }

    [Fact]
    public async Task ZA317_a_panel_without_changes_closes_without_asking()
    {
        await using var site = await Site.CreateAsync(answer: false);
        var panel = await site.OpenPanelAsync(hasChanges: false);

        await site.ClickCloseButtonAsync();

        Assert.Equal(0, site.Prompt.Asked);
        Assert.True((await panel.Result.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)).Cancelled);
    }

    [Fact]
    public async Task ZA317_Escape_asks_as_the_close_button_does()
    {
        await using var site = await Site.CreateAsync(answer: false);
        var panel = await site.OpenPanelAsync(hasChanges: true);

        await site.Renderer.Dispatcher.InvokeAsync(() => site.PanelInstance!.CloseFromEscapeAsync());

        Assert.Equal(1, site.Prompt.Asked);
        Assert.False(panel.Result.IsCompleted);
    }

    [Fact]
    public async Task ZA317_a_save_closes_without_asking()
    {
        await using var site = await Site.CreateAsync(answer: false);
        var panel = await site.OpenPanelAsync(hasChanges: true);

        await site.Renderer.Dispatcher.InvokeAsync(() => site.PanelInstance!.CloseAsync(ModalResult.Ok("saved")));

        Assert.Equal(0, site.Prompt.Asked);
        Assert.True((await panel.Result.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)).Confirmed);
    }

    [Fact]
    public async Task ZA317_leaving_a_page_with_unsaved_changes_asks_and_stay_stays()
    {
        await using var site = await Site.CreateAsync(answer: false);
        await site.Renderer.RenderAsync<GuardedPage>(new Dictionary<string, object?>
        {
            [nameof(GuardedPage.HasChanges)] = (Func<bool>)(() => true)
        });

        var kept = 0;
        site.TreeState.OnNavigationKept += () => kept++;

        var left = await site.Renderer.Dispatcher.InvokeAsync(() => site.Navigation.NavigateAsync("/admin/media"));

        Assert.False(left);
        Assert.Equal(1, site.Prompt.Asked);
        Assert.Equal("https://localhost/admin/content", site.Navigation.Uri);
        // The trees, which selected where they were going, are told the page is still the one shown
        Assert.Equal(1, kept);
    }

    [Fact]
    public async Task ZA317_a_page_and_a_panel_over_it_ask_once_for_one_navigation_and_discard_leaves()
    {
        await using var site = await Site.CreateAsync(answer: true, waitForAnswer: true);
        await site.Renderer.RenderAsync<GuardedPage>(new Dictionary<string, object?>
        {
            [nameof(GuardedPage.HasChanges)] = (Func<bool>)(() => true)
        });
        var panel = await site.OpenPanelAsync(hasChanges: true);

        var navigation = site.Renderer.Dispatcher.InvokeAsync(() => site.Navigation.NavigateAsync("/admin/media"));
        await site.Prompt.WaitUntilAskedAsync();
        site.Prompt.Answer();

        Assert.True(await navigation);
        Assert.Equal(1, site.Prompt.Asked);
        Assert.Equal("https://localhost/admin/media", site.Navigation.Uri);
        // The host closes its panels on a navigation, as before
        Assert.True((await panel.Result.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)).Cancelled);
    }

    [Fact]
    public async Task ZA317_going_to_the_address_already_shown_does_not_ask()
    {
        // A save that reloads its page, or a tree selecting the page shown again: the editor stays
        await using var site = await Site.CreateAsync(answer: false);
        await site.Renderer.RenderAsync<GuardedPage>(new Dictionary<string, object?>
        {
            [nameof(GuardedPage.HasChanges)] = (Func<bool>)(() => true)
        });

        Assert.True(await site.Renderer.Dispatcher.InvokeAsync(() => site.Navigation.NavigateAsync("/admin/content")));
        Assert.Equal(0, site.Prompt.Asked);
    }

    [Fact]
    public async Task ZA317_leaving_a_page_without_changes_does_not_ask()
    {
        await using var site = await Site.CreateAsync(answer: false);
        await site.Renderer.RenderAsync<GuardedPage>(new Dictionary<string, object?>
        {
            [nameof(GuardedPage.HasChanges)] = (Func<bool>)(() => false)
        });

        Assert.True(await site.Renderer.Dispatcher.InvokeAsync(() => site.Navigation.NavigateAsync("/admin/media")));
        Assert.Equal(0, site.Prompt.Asked);
    }

    [Fact]
    public async Task ZA317_the_default_prompt_asks_once_for_callers_that_ask_together()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        AdminRenderer.AddImportedServices(services);
        await using var provider = services.BuildServiceProvider();
        var dialogs = new DialogService(null, null);
        var opened = new List<string?>();
        dialogs.OnOpen += (title, _, _, _) => opened.Add(title);
        var prompt = new UnsavedChangesPrompt(dialogs, provider.GetRequiredService<IStringLocalizer<ZauberText>>());

        var first = prompt.ConfirmDiscardAsync();
        var second = prompt.ConfirmDiscardAsync();
        dialogs.Close(true);

        Assert.True(await first);
        Assert.True(await second);
        Assert.Equal(["Discard changes?"], opened);

        // Answered: the next one is a new question, and Stay is false
        var third = prompt.ConfirmDiscardAsync();
        dialogs.Close(false);
        Assert.False(await third);
        Assert.Equal(2, opened.Count);
    }

    private sealed class Site : IAsyncDisposable
    {
        private readonly ServiceProvider _provider;

        private Site(ServiceProvider provider, FakePrompt prompt)
        {
            _provider = provider;
            Prompt = prompt;
            Navigation = (LockableNavigationManager)provider.GetRequiredService<NavigationManager>();
            ModalService = (ModalService)provider.GetRequiredService<IModalService>();
            Renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        }

        public FakePrompt Prompt { get; }
        public LockableNavigationManager Navigation { get; }
        public ModalService ModalService { get; }
        public InteractiveRenderer Renderer { get; }
        public BlazoredModalInstance? PanelInstance { get; private set; }
        public TreeState TreeState => _provider.GetRequiredService<TreeState>();

        public static async Task<Site> CreateAsync(bool answer, bool waitForAnswer = false)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<IJSRuntime, NoJs>();
            services.AddSingleton<NavigationManager, LockableNavigationManager>();
            services.AddSingleton<IModalService, ModalService>();
            services.AddSingleton<IErrorBoundaryLogger, FailingErrorBoundaryLogger>();
            services.AddSingleton<TreeState>();
            var prompt = new FakePrompt(answer, waitForAnswer);
            services.AddSingleton<IUnsavedChangesPrompt>(prompt);
            AdminRenderer.AddImportedServices(services);
            var site = new Site(services.BuildServiceProvider(), prompt);
            await site.Renderer.RenderAsync<CascadingBlazoredModal>();
            return site;
        }

        public Task<IModalReference> OpenPanelAsync(bool hasChanges) =>
            Renderer.Dispatcher.InvokeAsync(() => ModalService.Show<GuardedPanel>("Edit block: Hero",
                new ModalParameters()
                    .Add(nameof(GuardedPanel.HasChanges), (Func<bool>)(() => hasChanges))
                    .Add(nameof(GuardedPanel.Opened), (Action<BlazoredModalInstance?>)(instance => PanelInstance = instance))));

        public Task ClickCloseButtonAsync() =>
            Renderer.RaiseAsync(Renderer.Elements().Single(e => e["class"] == "bm-close"), "onclick", new MouseEventArgs());

        public async ValueTask DisposeAsync()
        {
            Assert.Empty(Renderer.Errors);
            await Renderer.DisposeAsync();
            await _provider.DisposeAsync();
        }
    }

    internal sealed class FakePrompt(bool answer, bool waitForAnswer) : IUnsavedChangesPrompt
    {
        private readonly TaskCompletionSource _asked = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<bool> _answer = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private Task<bool>? _open;

        public int Asked { get; private set; }

        public Task<bool> ConfirmDiscardAsync()
        {
            // As the real prompt: who asks while the question is open shares it
            if (_open is { IsCompleted: false })
            {
                return _open;
            }

            Asked++;
            _asked.TrySetResult();
            _open = waitForAnswer ? _answer.Task : Task.FromResult(answer);
            return _open;
        }

        public Task WaitUntilAskedAsync() => _asked.Task.WaitAsync(TimeSpan.FromSeconds(10));

        public void Answer() => _answer.TrySetResult(answer);
    }

    /// <summary>A side panel's editor with a guard.</summary>
    internal sealed class GuardedPanel : ComponentBase
    {
        [CascadingParameter] public BlazoredModalInstance? Panel { get; set; }
        [Parameter] public Func<bool> HasChanges { get; set; } = () => false;
        [Parameter] public Action<BlazoredModalInstance?> Opened { get; set; } = _ => { };

        protected override void OnInitialized() => Opened(Panel);

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<UnsavedChangesGuard>(0);
            builder.AddComponentParameter(1, nameof(UnsavedChangesGuard.HasChanges), HasChanges);
            builder.CloseComponent();
        }
    }

    /// <summary>A page's editor with a guard.</summary>
    internal sealed class GuardedPage : ComponentBase
    {
        [Parameter] public Func<bool> HasChanges { get; set; } = () => false;

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<UnsavedChangesGuard>(0);
            builder.AddComponentParameter(1, nameof(UnsavedChangesGuard.HasChanges), HasChanges);
            builder.CloseComponent();
        }
    }

    // A panel's content that throws is caught by the panel's boundary: here, a test failure
    private sealed class FailingErrorBoundaryLogger : IErrorBoundaryLogger
    {
        public ValueTask LogErrorAsync(Exception exception) => throw new InvalidOperationException("A panel failed", exception);
    }

    private sealed class NoJs : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => default;
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => default;
    }
}
