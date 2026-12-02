using Blazored.Modal;
using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Radzen;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Shared;

namespace ZauberCMS.Components.Tests.Shared;

/// <summary>
/// The one side-panel shell (UI redesign R3.1, UI guide §6.6, mock-ups K04): what <see cref="DialogExtensions.OpenSidePanel{T}(IModalService, string, Dictionary{string, object}?)"/>
/// draws. One width (no size class), a header with the title (an h2 naming the dialog), the sub line and icon when
/// given, and close; a panel opened over another stacks: the one under it is a level deeper (its depth moves it
/// left, CSS), inert, and shows its peek; the top one has the breadcrumb and Back, which go back down. The browser's
/// side (geometry, focus) is <c>tests/ZauberCMS.Admin.E2E/SidePanelTests</c>.
/// </summary>
public class SidePanelShellTests
{
    [Fact]
    public async Task A_side_panel_has_the_one_width_and_its_header()
    {
        await using var site = await Site.CreateAsync();
        await site.OpenAsync("Move", subtitle: "Careers", icon: "drive_file_move");

        // No size: the one width is the shell's (guide §6.6, L-6); OpenSidePanel chose Large before
        var dialog = Assert.Single(site.Elements(), e => e["role"] == "dialog");
        Assert.Equal("blazored-modal zauber-panel", dialog["class"]);
        var container = Assert.Single(site.Elements(), e => e["class"]?.StartsWith("bm-container", StringComparison.Ordinal) == true);
        Assert.Contains("side-panel", container["class"], StringComparison.Ordinal);
        Assert.DoesNotContain("zauber-panel-stacked", container["class"], StringComparison.Ordinal);
        Assert.Equal("--zc-panel-depth: 0", container["style"]);

        // The title names the dialog, the sub line describes it; the icon is a tile before them
        var title = Assert.Single(site.Elements(), e => e.Name == "h2");
        Assert.Equal("Move", title.Text);
        Assert.Equal(title["id"], dialog["aria-labelledby"]);
        var subtitle = Assert.Single(site.Elements(), e => e["class"] == "zauber-meta zauber-panel-subtitle");
        Assert.Equal("Careers", subtitle.Text);
        Assert.Equal(subtitle["id"], dialog["aria-describedby"]);
        Assert.Single(site.Elements(), e => e["class"] == "zauber-panel-icon");

        // A single panel: no breadcrumb, no Back, no peek, nothing inert
        Assert.DoesNotContain(site.Elements(), e => e.Name == "nav");
        Assert.DoesNotContain(site.Elements(), e => e["class"] == "zauber-panel-peek");
        Assert.DoesNotContain(site.Elements(), e => e["aria-label"]?.StartsWith("Back to", StringComparison.Ordinal) == true);
        Assert.Equal("False", Assert.Single(site.Elements(), e => e["class"] == "zauber-panel-frame")["inert"] ?? "False");
        Assert.Single(site.Elements(), e => e["class"] == "bm-close" && e["aria-label"] == "Close");
    }

    [Fact]
    public async Task A_panel_without_a_sub_line_or_icon_draws_neither()
    {
        await using var site = await Site.CreateAsync();
        await site.OpenAsync("Choose content");

        var dialog = Assert.Single(site.Elements(), e => e["role"] == "dialog");
        Assert.Null(dialog["aria-describedby"]);
        Assert.DoesNotContain(site.Elements(), e => e["class"]?.Contains("zauber-panel-subtitle", StringComparison.Ordinal) == true);
        Assert.DoesNotContain(site.Elements(), e => e["class"] == "zauber-panel-icon");
    }

    [Fact]
    public async Task A_panel_opened_over_another_stacks_a_level_deeper()
    {
        await using var site = await Site.CreateAsync();
        await site.OpenAsync("Edit Journal");
        await site.OpenAsync("Choose content");
        await site.OpenAsync("Choose media");

        // Bottom first: each panel's depth is the number of panels over it; the first one draws the scrim
        var containers = site.Containers();
        Assert.Equal(["--zc-panel-depth: 2", "--zc-panel-depth: 1", "--zc-panel-depth: 0"], containers.Select(c => c["style"]));
        Assert.DoesNotContain("zauber-panel-stacked", containers[0]["class"], StringComparison.Ordinal);
        Assert.Contains("zauber-panel-stacked", containers[1]["class"], StringComparison.Ordinal);
        Assert.Contains("zauber-panel-below", containers[1]["class"], StringComparison.Ordinal);
        Assert.DoesNotContain("zauber-panel-below", containers[2]["class"], StringComparison.Ordinal);

        // The panels under the top one are inert, and each shows its peek: its level and name
        Assert.Equal(["True", "True", "False"],
            site.Elements().Where(e => e["class"] == "zauber-panel-frame").Select(e => e["inert"] ?? "False"));
        var peeks = site.Elements().Where(e => e["class"] == "zauber-panel-peek-back").ToList();
        Assert.Equal(["Back to level 1, Edit Journal", "Back to level 2, Choose content"], peeks.Select(p => p["aria-label"]));
        Assert.Equal(["Edit Journal", "Choose content"],
            site.Elements().Where(e => e["class"] == "zauber-panel-peek-name").Select(e => e.Text));

        // The top panel's breadcrumb: the panels under it, then itself; Back names the panel under it
        Assert.Equal(3, site.Instances().Count);
        var crumbs = site.Elements().Where(e => e["class"] == "zauber-panel-crumb").Select(e => e.Text).ToList();
        // Every panel draws its own breadcrumb: the second one's, then the third one's
        Assert.Equal(["Edit Journal", "Edit Journal", "Choose content"], crumbs);
        Assert.Equal("Choose media", site.Elements().Last(e => e["class"] == "zauber-panel-crumb-current").Text);
        Assert.Equal("Where you are", site.Elements().Last(e => e.Name == "nav")["aria-label"]);
        Assert.Contains(site.Elements(), e => e["aria-label"] == "Back to Choose content");
    }

    [Fact]
    public async Task A_panel_deeper_than_three_peeks_is_not_drawn_and_has_no_peek()
    {
        await using var site = await Site.CreateAsync();
        foreach (var title in new[] { "One", "Two", "Three", "Four", "Five" })
        {
            await site.OpenAsync(title);
        }

        var containers = site.Containers();
        Assert.Contains("zauber-panel-hidden", containers[0]["class"], StringComparison.Ordinal);
        Assert.DoesNotContain("zauber-panel-hidden", containers[1]["class"], StringComparison.Ordinal);
        Assert.Equal(["Back to level 2, Two", "Back to level 3, Three", "Back to level 4, Four"],
            site.Elements().Where(e => e["class"] == "zauber-panel-peek-back").Select(p => p["aria-label"]));
    }

    [Fact]
    public async Task The_breadcrumb_the_peek_and_Back_close_the_panels_over_their_level()
    {
        await using var site = await Site.CreateAsync();
        var first = await site.OpenAsync("One");
        var second = await site.OpenAsync("Two");
        var third = await site.OpenAsync("Three");

        // Back: the top panel closes, as cancelled
        await site.ClickAsync(site.Elements().Single(e => e["aria-label"] == "Back to Two"));
        Assert.True((await third.Result.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)).Cancelled);
        Assert.Equal(2, site.Instances().Count);

        // The first panel's peek: every panel over it closes
        var fourth = await site.OpenAsync("Four");
        await site.ClickAsync(site.Elements().Single(e => e["aria-label"] == "Back to level 1, One"));
        Assert.True((await fourth.Result.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)).Cancelled);
        Assert.True((await second.Result.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)).Cancelled);
        Assert.False(first.Result.IsCompleted);
        Assert.Single(site.Instances());

        // A crumb: the same
        var fifth = await site.OpenAsync("Five");
        await site.ClickAsync(site.Elements().Single(e => e["class"] == "zauber-panel-crumb" && e.Text == "One"));
        Assert.True((await fifth.Result.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)).Cancelled);
        Assert.False(first.Result.IsCompleted);
    }

    [Fact]
    public async Task A_click_on_the_scrim_closes_the_top_panel_only()
    {
        await using var site = await Site.CreateAsync();
        var first = await site.OpenAsync("One");
        var second = await site.OpenAsync("Two");

        // The scrim is the first panel's container (the ones over it let a click through): the top panel closes
        var scrim = site.Containers()[0];
        await site.Renderer.RaiseAsync(scrim, "onmousedown", new MouseEventArgs());
        await site.Renderer.RaiseAsync(site.Containers()[0], "onmouseup", new MouseEventArgs());

        Assert.True((await second.Result.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)).Cancelled);
        Assert.False(first.Result.IsCompleted);
    }

    [Fact]
    public async Task A_panel_s_content_is_not_handed_its_parameters_again_when_a_panel_opens_over_it()
    {
        // The shell draws again as the stack changes; a panel that sets itself up in OnParametersSet (most do) would
        // lose what was typed in it when a picker opened over it
        await using var site = await Site.CreateAsync();
        await site.OpenAsync("One");
        var probe = Assert.Single(site.Renderer.Components<Probe>());
        Assert.Equal(1, probe.ParametersSet);

        await site.OpenAsync("Two");
        await site.OpenAsync("Three");
        await site.ClickAsync(site.Elements().Single(e => e["aria-label"] == "Back to Two"));

        Assert.Equal(1, probe.ParametersSet);
    }

    [Fact]
    public async Task ZA712_SetTitle_shows_the_new_title_and_the_panels_over_it_follow()
    {
        // The panel's frame was drawn once (its focus trap never drew again), so a title set later never showed
        await using var site = await Site.CreateAsync();
        await site.OpenAsync("Edit block: Hero");
        await site.OpenAsync("Choose content");
        var first = site.Instances()[0];

        await site.Renderer.Dispatcher.InvokeAsync(() => first.SetTitle("Edit block: Banner"));

        Assert.Equal(["Edit block: Banner", "Choose content"], site.Elements().Where(e => e.Name == "h2").Select(e => e.Text));
        Assert.Equal("Edit block: Banner", site.Elements().Single(e => e["class"] == "zauber-panel-crumb").Text);
        Assert.Equal("Back to level 1, Edit block: Banner", site.Elements().Single(e => e["class"] == "zauber-panel-peek-back")["aria-label"]);

        // And it stays when the panels change again
        await site.OpenAsync("Choose media");
        Assert.Equal("Edit block: Banner", site.Elements().First(e => e.Name == "h2").Text);
    }

    [Fact]
    public async Task A_close_asked_for_twice_asks_once_and_closes_once()
    {
        // Escape, Back, a peek and a click beside it can all ask while "Discard changes?" is open or the panel slides
        // away: one question, one close, one result
        var prompt = new CountingPrompt();
        await using var site = await Site.CreateAsync(prompt);
        var first = await site.OpenAsync("One");
        var panel = await site.Renderer.Dispatcher.InvokeAsync(() => site.ModalService.OpenSidePanel<GuardedProbe>("Two"));
        var instance = site.Instances()[^1];

        Task<bool> asked = null!, again = null!;
        await site.Renderer.Dispatcher.InvokeAsync(() =>
        {
            asked = instance.RequestCloseAsync();
            again = instance.RequestCloseAsync();
        });
        await prompt.Asked.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        var fromPeek = site.ClickAsync(site.Elements().Single(e => e["aria-label"] == "Back to level 1, One"));
        prompt.Answer(true);

        Assert.True(await asked);
        Assert.True(await again);
        await fromPeek;
        Assert.Equal(1, prompt.Count);
        Assert.True((await panel.Result.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)).Cancelled);
        Assert.False(first.Result.IsCompleted);
        Assert.Single(site.Instances());
    }

    [Fact]
    public async Task A_centred_modal_keeps_the_package_s_look()
    {
        // Show without the side-panel position: the package's own dialog, with its size, and no shell
        await using var site = await Site.CreateAsync();
        await site.Renderer.Dispatcher.InvokeAsync(() => site.ModalService.Show<Probe>("Centred",
            new ModalOptions { Size = ModalSize.Small, Subtitle = "Not shown", Icon = "info" }));

        var dialog = Assert.Single(site.Elements(), e => e["role"] == "dialog");
        Assert.Equal("blazored-modal size-small", dialog["class"]);
        Assert.Single(site.Elements(), e => e["class"] == "bm-header");
        Assert.DoesNotContain(site.Elements(), e => e["class"]?.StartsWith("zauber-panel", StringComparison.Ordinal) == true);
        Assert.Equal("Centred", Assert.Single(site.Elements(), e => e.Name == "h2").Text);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ZA1366_Empty_or_whitespace_RootName_renders_no_unnamed_crumb_and_keeps_level_1_chip(string? rootName)
    {
        await using var site = await Site.CreateAsync();
        await site.OpenAsync("Hero");
        var instance = site.Instances()[0];
        await site.Renderer.Dispatcher.InvokeAsync(() => instance.SetLevel(new StubLevel(rootName, level: 1)));

        // No empty or whitespace-only crumb button, no stray separator, and Level 1 chip stays visible (ZA-1366)
        var crumbButtons = site.Elements().Where(e => e["class"]?.Contains("zauber-panel-crumb", StringComparison.Ordinal) == true && e.Name == "button").ToList();
        Assert.Empty(crumbButtons);
        Assert.DoesNotContain(site.Elements(), e => e["class"]?.Contains("zauber-panel-crumb-separator", StringComparison.Ordinal) == true);
        var levelChip = Assert.Single(site.Elements(), e => e["class"] == "zauber-panel-level");
        Assert.Contains("Level 1", levelChip.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ZA1370_Read_only_level_omits_keeping_changes_on_Back_and_folded_menu()
    {
        await using var site = await Site.CreateAsync();
        await site.OpenAsync("Before you visit");
        await site.Renderer.Dispatcher.InvokeAsync(() => site.Instances()[0].SetLevel(new StubLevel("Home", level: 1, readOnly: true)));
        await site.OpenAsync("Getting here");
        await site.Renderer.Dispatcher.InvokeAsync(() => site.Instances()[1].SetLevel(new StubLevel("Home", level: 2, backLabel: null, readOnly: true)));

        // Back uses the standard "Back to {parent}" label rather than "keeping changes"
        var back = Assert.Single(site.Elements(), e => e["aria-label"] == "Back to Before you visit");
        Assert.DoesNotContain("keeping changes", back["aria-label"]!, StringComparison.OrdinalIgnoreCase);

        // Folded levels menu ("…") omits "Your changes on each level are kept" on read-only panels (ZA-1370)
        var menu = Assert.Single(site.Renderer.Components<ZauberCMS.Components.Editors.Components.BlockRowMenu>());
        Assert.Null(menu.MenuInfo);
    }

    private sealed class StubLevel(string? rootName, int? level, string? backLabel = null, bool readOnly = false) : ISidePanelLevel
    {
        public string? RootName => rootName;
        public int? Level => level;
        public string? BackLabel => backLabel;
        public string? CloseLabel => "Close all panels";
        public bool ReadOnly => readOnly;
        public Task<bool> GoBackAsync() => Task.FromResult(true);
        public Task CloseAllAsync() => Task.CompletedTask;
    }

    /// <summary>A panel's content that counts how often it is handed its parameters.</summary>
    internal sealed class Probe : ComponentBase
    {
        // An object: handed in again, Blazor counts it as changed and sets the parameters again (a panel's usual
        // parameters: the item it edits, a callback)
        [Parameter] public object? Item { get; set; }

        public int ParametersSet { get; private set; }

        protected override void OnParametersSet() => ParametersSet++;

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "p");
            builder.AddContent(1, "Panel content");
            builder.CloseElement();
        }
    }

    /// <summary>A panel's content with unsaved changes.</summary>
    internal sealed class GuardedProbe : ComponentBase
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<UnsavedChangesGuard>(0);
            builder.AddComponentParameter(1, nameof(UnsavedChangesGuard.HasChanges), (Func<bool>)(() => true));
            builder.CloseComponent();
        }
    }

    /// <summary>"Discard changes?" counted: each call asks anew, answered when the test says.</summary>
    private sealed class CountingPrompt : IUnsavedChangesPrompt
    {
        private readonly TaskCompletionSource<bool> _answer = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource Asked { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int Count { get; private set; }

        public Task<bool> ConfirmDiscardAsync()
        {
            Count++;
            Asked.TrySetResult();
            return _answer.Task;
        }

        public void Answer(bool discard) => _answer.TrySetResult(discard);
    }

    private sealed class Site : IAsyncDisposable
    {
        private readonly ServiceProvider _provider;

        private Site(ServiceProvider provider)
        {
            _provider = provider;
            ModalService = (ModalService)provider.GetRequiredService<IModalService>();
            Renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        }

        public ModalService ModalService { get; }
        public InteractiveRenderer Renderer { get; }

        public static async Task<Site> CreateAsync(IUnsavedChangesPrompt? prompt = null)
        {
            var services = new ServiceCollection();
            if (prompt != null)
            {
                services.AddSingleton(prompt);
            }

            services.AddLogging();
            services.AddSingleton<IJSRuntime, NoJs>();
            services.AddSingleton<NavigationManager, LockableNavigationManager>();
            services.AddSingleton<IModalService, ModalService>();
            services.AddRadzenComponents();
            services.AddSingleton<IErrorBoundaryLogger, FailingErrorBoundaryLogger>();
            AdminRenderer.AddImportedServices(services);
            var site = new Site(services.BuildServiceProvider());
            await site.Renderer.RenderAsync<CascadingBlazoredModal>();
            return site;
        }

        public Task<IModalReference> OpenAsync(string title, string? subtitle = null, string? icon = null) =>
            Renderer.Dispatcher.InvokeAsync(() => ModalService.OpenSidePanel<Probe>(title, subtitle, icon,
                new Dictionary<string, object> { [nameof(Probe.Item)] = new object() }));

        public IReadOnlyList<RenderedElement> Elements() => Renderer.Elements();

        public List<RenderedElement> Containers() =>
            Elements().Where(e => e["class"]?.StartsWith("bm-container", StringComparison.Ordinal) == true).ToList();

        public IReadOnlyList<BlazoredModalInstance> Instances() => Renderer.Components<BlazoredModalInstance>().ToList();

        public Task ClickAsync(RenderedElement element) => Renderer.RaiseAsync(element, "onclick", new MouseEventArgs());

        public async ValueTask DisposeAsync()
        {
            Assert.Empty(Renderer.Errors);
            await Renderer.DisposeAsync();
            await _provider.DisposeAsync();
        }
    }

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
