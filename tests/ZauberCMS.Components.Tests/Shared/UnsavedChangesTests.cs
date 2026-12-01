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
    public async Task D362_a_panel_s_title_is_its_dialog_s_h2_in_the_page_title_role()
    {
        // Under the page's h1, the panel's groups h3s (AdminHeading Group); it was a browser-default h3 (ZA-512)
        await using var site = await Site.CreateAsync(answer: false);
        await site.OpenPanelAsync(hasChanges: false);

        var title = Assert.Single(site.Renderer.Elements(), e => e["class"]?.Contains("bm-title", StringComparison.Ordinal) == true);
        Assert.Equal("h2", title.Name);
        Assert.Equal("bm-title zauber-page-title", title["class"]);
        Assert.Equal("Edit block: Hero", title.Text);
        var dialog = Assert.Single(site.Renderer.Elements(), e => e["role"] == "dialog");
        Assert.Equal(title["id"], dialog["aria-labelledby"]);
    }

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
    public async Task ZA351_a_page_whose_item_is_gone_leaves_without_asking_its_guard_or_a_panel_over_it()
    {
        // The media item (or page) open in its editor was binned: nothing is left to save, so leaving does not ask,
        // and Stay could only have kept a form that cannot save
        await using var site = await Site.CreateAsync(answer: false);
        await site.Renderer.RenderAsync<GuardedPage>(new Dictionary<string, object?>
        {
            [nameof(GuardedPage.HasChanges)] = (Func<bool>)(() => true)
        });
        var panel = await site.OpenPanelAsync(hasChanges: true);
        var leaving = site.Renderer.Dispatcher.InvokeAsync(() =>
            site.UnsavedChanges.NavigateWithoutAskingAsync("/admin/media"));
        await leaving;
        await site.WaitForAddressAsync("https://localhost/admin/media");

        Assert.Equal(0, site.Prompt.Asked);
        Assert.True((await panel.Result.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)).Cancelled);
    }

    [Fact]
    public async Task ZA351_only_that_navigation_goes_without_asking()
    {
        await using var site = await Site.CreateAsync(answer: false);
        await site.Renderer.RenderAsync<GuardedPage>(new Dictionary<string, object?>
        {
            [nameof(GuardedPage.HasChanges)] = (Func<bool>)(() => true)
        });

        await site.Renderer.Dispatcher.InvokeAsync(() => site.UnsavedChanges.NavigateWithoutAskingAsync("/admin/media"));
        await site.WaitForAddressAsync("https://localhost/admin/media");

        // The next one, the guard still there with its changes, asks as before
        Assert.False(await site.Renderer.Dispatcher.InvokeAsync(() => site.Navigation.NavigateAsync("/admin/settings")));
        Assert.Equal(1, site.Prompt.Asked);
    }

    [Fact]
    public async Task ZA351_the_address_left_for_is_let_through_by_every_guard_and_no_other()
    {
        var navigation = new UnmovingNavigationManager();
        using var unsavedChanges = new UnsavedChangesNavigation(navigation, new NoJs());

        await unsavedChanges.NavigateWithoutAskingAsync("/admin/media");

        // Each guard of the page and its panels is asked about the one navigation
        Assert.True(unsavedChanges.LetsThrough("https://localhost/admin/media"));
        Assert.True(unsavedChanges.LetsThrough("/admin/media"));
        Assert.Equal("https://localhost/admin/media", navigation.Requested);

        // Another navigation asked about (the first was stopped elsewhere): it asks, and so does the first after it
        Assert.False(unsavedChanges.LetsThrough("https://localhost/admin/settings"));
        Assert.False(unsavedChanges.LetsThrough("https://localhost/admin/media"));
    }

    [Fact]
    public async Task ZA351_reaching_the_address_forgets_it()
    {
        await using var site = await Site.CreateAsync(answer: false);
        await site.Renderer.Dispatcher.InvokeAsync(() => site.UnsavedChanges.NavigateWithoutAskingAsync("/admin/media"));
        await site.WaitForAddressAsync("https://localhost/admin/media");

        // Back to it later (Back, a link) is an ordinary navigation again
        Assert.False(site.UnsavedChanges.LetsThrough("https://localhost/admin/media"));
    }

    [Fact]
    public async Task ZP040_the_guard_asked_again_by_its_script_answers_with_the_changes_now()
    {
        // A child that edits its own part (a content type's property row) does not render the editor: its script asks
        // the guard again, so the browser's question on a reload is right
        await using var site = await Site.CreateAsync(answer: false);
        var changes = false;
        await site.Renderer.RenderAsync<GuardedPage>(new Dictionary<string, object?>
        {
            [nameof(GuardedPage.HasChanges)] = (Func<bool>)(() => changes)
        });
        var guard = site.Renderer.Components<UnsavedChangesGuard>().Single();

        Assert.False(await site.Renderer.Dispatcher.InvokeAsync(guard.RecheckChanges));
        changes = true;
        Assert.True(await site.Renderer.Dispatcher.InvokeAsync(guard.RecheckChanges));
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
        Assert.Equal(["Discard unsaved changes?"], opened);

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
        public UnsavedChangesNavigation UnsavedChanges => _provider.GetRequiredService<UnsavedChangesNavigation>();

        /// <summary>Waits for a navigation started without being awaited (NavigateTo) to reach <paramref name="uri"/>.</summary>
        public async Task WaitForAddressAsync(string uri)
        {
            var until = DateTime.UtcNow.AddSeconds(10);
            while (Navigation.Uri != uri && DateTime.UtcNow < until)
            {
                await Task.Delay(10, TestContext.Current.CancellationToken);
            }

            Assert.Equal(uri, Navigation.Uri);
        }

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
            services.AddSingleton<UnsavedChangesNavigation>();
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

    // A navigation manager that records where it was sent and goes nowhere
    private sealed class UnmovingNavigationManager : NavigationManager
    {
        public UnmovingNavigationManager() => Initialize("https://localhost/", "https://localhost/admin/content");

        public string? Requested { get; private set; }

        protected override void NavigateToCore(string uri, NavigationOptions options) => Requested = ToAbsoluteUri(uri).ToString();
    }

    private sealed class NoJs : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => default;
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => default;
    }
}
