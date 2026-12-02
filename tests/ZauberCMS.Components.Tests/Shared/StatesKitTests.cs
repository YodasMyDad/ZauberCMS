using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Shared;

namespace ZauberCMS.Components.Tests.Shared;

/// <summary>
/// The states kit (Roadmap R3.3; UI-UX guide §6.1, §6.12, §7.9, §9; mock-ups <c>screens-05-12/s12-g</c>, <c>s09-c</c>,
/// <c>s10-a</c>): the skeleton after 300 ms and kept 300 ms, the empty state with only a real action, the inline error
/// whose Retry loads again and takes the focus to the region, and a button that is busy without being disabled. The
/// clock is moved by hand (<see cref="ManualTimeProvider"/>), so the times are exact.
/// </summary>
public class StatesKitTests
{
    private static readonly TimeSpan Ms = TimeSpan.FromMilliseconds(1);

    [Fact]
    public void Skeleton_waits_300ms()
    {
        using var context = NewContext(out var time);
        var region = context.Render<AdminLoadRegion>(p => p
            .Add(r => r.Name, "Journal")
            .Add(r => r.Loading, true)
            .AddChildContent("<p class=\"rows\">Rows</p>"));

        // 0–300 ms: the region keeps its frame and row heights, nothing drawn; it is busy
        Assert.Equal("true", Region(region).GetAttribute("aria-busy"));
        Assert.Single(region.FindAll(".zauber-skeleton.is-waiting"));
        Assert.Empty(region.FindAll(".rows"));
        time.Advance(299 * Ms);
        Assert.Single(region.FindAll(".zauber-skeleton.is-waiting"));

        // From 300 ms: the bars
        time.Advance(Ms);
        region.WaitForAssertion(() => Assert.Empty(region.FindAll(".zauber-skeleton.is-waiting")));
        Assert.NotEmpty(region.FindAll(".zauber-skeleton .rz-skeleton"));

        // The load ends 100 ms later: the skeleton stays until it has shown for 300 ms, so it never flashes
        time.Advance(100 * Ms);
        region.Render(p => p.Add(r => r.Loading, false));
        Assert.Single(region.FindAll(".zauber-skeleton"));
        Assert.Equal("true", Region(region).GetAttribute("aria-busy"));
        time.Advance(199 * Ms);
        Assert.Single(region.FindAll(".zauber-skeleton"));
        time.Advance(Ms);

        // Then the rows, aria-busy false, and the polite "loaded" for screen readers (guide §9, RV-110)
        region.WaitForAssertion(() => Assert.Single(region.FindAll(".rows")));
        Assert.Empty(region.FindAll(".zauber-skeleton"));
        Assert.Equal("false", Region(region).GetAttribute("aria-busy"));
        Assert.Equal("Journal loaded.", region.Find("[role=status]").TextContent.Trim());

        // A load that ends inside 300 ms goes straight to the rows: no skeleton, nothing to announce
        region.Render(p => p.Add(r => r.Loading, true));
        Assert.Equal(string.Empty, region.Find("[role=status]").TextContent.Trim());
        time.Advance(200 * Ms);
        region.Render(p => p.Add(r => r.Loading, false));
        Assert.Single(region.FindAll(".rows"));
        Assert.Empty(region.FindAll(".zauber-skeleton"));
        time.Advance(TimeSpan.FromSeconds(1));
        Assert.Single(region.FindAll(".rows"));
        Assert.Equal(string.Empty, region.Find("[role=status]").TextContent.Trim());
    }

    [Fact]
    public void A_new_load_while_the_skeleton_shows_keeps_it_up()
    {
        using var context = NewContext(out var time);
        var region = context.Render<AdminLoadRegion>(p => p
            .Add(r => r.Name, "Journal")
            .Add(r => r.Loading, true)
            .AddChildContent("<p class=\"rows\">Rows</p>"));
        time.Advance(300 * Ms);
        region.WaitForAssertion(() => Assert.Empty(region.FindAll(".zauber-skeleton.is-waiting")));

        // The load ends and another starts before the skeleton's least time is up (a Retry, a filter): the bars stay,
        // with no blink back to the empty frame
        time.Advance(100 * Ms);
        region.Render(p => p.Add(r => r.Loading, false));
        region.Render(p => p.Add(r => r.Loading, true));
        Assert.Single(region.FindAll(".zauber-skeleton"));
        Assert.Empty(region.FindAll(".zauber-skeleton.is-waiting"));
        time.Advance(TimeSpan.FromSeconds(1));
        Assert.Single(region.FindAll(".zauber-skeleton"));
        Assert.Empty(region.FindAll(".zauber-skeleton.is-waiting"));

        region.Render(p => p.Add(r => r.Loading, false));
        region.WaitForAssertion(() => Assert.Single(region.FindAll(".rows")));
    }

    // ZA-964: a list sorted from its header (or paged, or reloaded after a change) whose load yields (SQL Server,
    // PostgreSQL; SQLite's calls end at once): the region drew its hidden skeleton in place of the rows for the first
    // 300 ms, so the rows blinked out and the sort button that had the focus went, the focus falling to the page. A
    // reload keeps the rows and the button while it waits; when the bars then take their place, the region takes the
    // focus first
    [Fact]
    public async Task ZA964_a_reload_keeps_the_content_while_it_waits_then_the_region_takes_the_focus()
    {
        using var context = NewContext(out var time);
        var script = context.JSInterop.SetupModule("./_content/ZauberCMS.Components/Shared/AdminLoadRegion.razor.js");
        script.SetupVoid("holdFocus", _ => true).SetVoidResult();
        var host = context.Render<ReloadingHost>();
        Assert.Single(host.FindAll("button.sort"));
        Assert.Equal("false", Region(host).GetAttribute("aria-busy"));
        // The region's element reference, as the first render gave it
        var regionId = Region(host).GetAttribute("blazor:elementReference");
        Assert.False(string.IsNullOrEmpty(regionId));

        // The sort's load yields: the region is busy, the rows and the button stay for 300 ms
        var sorted = host.Find("button.sort").ClickAsync(new MouseEventArgs());
        Assert.Equal("true", Region(host).GetAttribute("aria-busy"));
        Assert.Single(host.FindAll("button.sort"));
        Assert.Empty(host.FindAll(".zauber-skeleton"));
        time.Advance(299 * Ms);
        Assert.Single(host.FindAll("button.sort"));
        Assert.Empty(script.Invocations);

        // From 300 ms the bars, the focus first given to the region (when it was in the rows; the script looks)
        time.Advance(Ms);
        host.WaitForAssertion(() => Assert.NotEmpty(host.FindAll(".zauber-skeleton .rz-skeleton")));
        Assert.Empty(host.FindAll(".zauber-skeleton.is-waiting"));
        var held = Assert.Single(script.Invocations);
        Assert.Equal("holdFocus", held.Identifier);
        Assert.Equal(regionId, ((ElementReference)held.Arguments[0]!).Id);

        // Loaded: the rows again, said politely
        await host.InvokeAsync(host.Instance.Loaded);
        await sorted;
        time.Advance(300 * Ms);
        host.WaitForAssertion(() => Assert.Single(host.FindAll("button.sort")));
        Assert.Equal("Journal loaded.", host.Find("[role=status]").TextContent.Trim());

        // A reload that ends inside 300 ms never takes the rows away, and moves no focus
        var again = host.Find("button.sort").ClickAsync(new MouseEventArgs());
        time.Advance(200 * Ms);
        Assert.Single(host.FindAll("button.sort"));
        await host.InvokeAsync(host.Instance.Loaded);
        await again;
        time.Advance(TimeSpan.FromSeconds(1));
        Assert.Single(host.FindAll("button.sort"));
        Assert.Single(script.Invocations);
    }

    // R3.4, c02-b: the content workspace draws the band's and the footer's skeleton outside the region, while the
    // region says its bars show; nothing on a load that ends inside 300 ms
    [Fact]
    public void Skeleton_changed_says_when_the_bars_show_and_go()
    {
        using var context = NewContext(out var time);
        var changes = new List<bool>();
        var region = context.Render<AdminLoadRegion>(p => p
            .Add(r => r.Name, "Retrofit first")
            .Add(r => r.Loading, true)
            .Add(r => r.SkeletonChanged, (bool shown) => changes.Add(shown))
            .AddChildContent("<p class=\"rows\">Rows</p>"));

        time.Advance(299 * Ms);
        Assert.Empty(changes);
        time.Advance(Ms);
        region.WaitForAssertion(() => Assert.Equal([true], changes));

        // Loaded 100 ms after the bars came: they stay their 300 ms, and only then go
        time.Advance(100 * Ms);
        region.Render(p => p.Add(r => r.Loading, false));
        Assert.Equal([true], changes);
        time.Advance(199 * Ms);
        Assert.Equal([true], changes);
        time.Advance(Ms);
        region.WaitForAssertion(() => Assert.Equal([true, false], changes));
        Assert.Single(region.FindAll(".rows"));

        // A fast load: no bars, nothing said
        region.Render(p => p.Add(r => r.Loading, true));
        time.Advance(100 * Ms);
        region.Render(p => p.Add(r => r.Loading, false));
        time.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal([true, false], changes);
    }

    // R3.4, c02-c: a page's state in place of its workspace: the neutral tile, the page's h1, its line and the link to
    // the section's start, drawn as the primary button; no link without its address (no dead control)
    [Fact]
    public void Page_state_is_the_h1_its_line_and_a_link()
    {
        using var context = NewContext(out _);
        var state = context.Render<AdminPageState>(p => p
            .Add(s => s.Title, "Content not found")
            .Add(s => s.Text, "There's no page at this address.")
            .Add(s => s.ActionText, "Go to Content")
            .Add(s => s.ActionUrl, "/admin/content"));

        Assert.Equal("Content not found", state.Find("h1").TextContent.Trim());
        Assert.Equal("true", state.Find(".zauber-page-state-tile").GetAttribute("aria-hidden"));
        Assert.Equal("search_off", state.Find(".zauber-page-state-tile .rzi").TextContent.Trim());
        Assert.Equal("There's no page at this address.", state.Find(".zauber-page-state-text").TextContent.Trim());
        var link = state.Find("a.zauber-page-state-action");
        Assert.Equal("/admin/content", link.GetAttribute("href"));
        Assert.Contains("rz-primary", link.ClassList);
        Assert.Equal("Go to Content", link.TextContent.Trim());

        state.Render(p => p.Add(s => s.ActionUrl, (string?)null));
        Assert.Empty(state.FindAll("a"));
    }

    [Fact]
    public void Empty_state_requires_a_real_action()
    {
        using var context = NewContext(out _);

        // An action's text with nothing behind it draws no button: no action is better than a fake one (guide §2.1)
        var fake = context.Render<AdminEmptyState>(p => p
            .Add(e => e.Icon, "delete")
            .Add(e => e.Title, "The recycle bin is empty")
            .Add(e => e.Text, "Pages you move to the recycle bin wait here until you restore them or delete them for good.")
            .Add(e => e.ActionText, "Empty recycle bin"));
        Assert.Empty(fake.FindAll("button"));
        Assert.Equal("The recycle bin is empty", fake.Find("h2").TextContent.Trim());
        Assert.Contains("is-neutral", fake.Find(".zauber-empty-tile").ClassList);

        // A real one: the one primary action, and the tile in the accent (the next step is to create something)
        var created = 0;
        var real = context.Render<AdminEmptyState>(p => p
            .Add(e => e.Icon, "note_add")
            .Add(e => e.Title, "This site has no pages yet")
            .Add(e => e.HeadingLevel, 3)
            .Add(e => e.ActionText, "Create content")
            .Add(e => e.ActionIcon, "add")
            .Add(e => e.OnAction, () => created++));
        var create = Assert.Single(real.FindAll("button"));
        Assert.Equal("Create content", create.QuerySelector(".rz-button-text")!.TextContent.Trim());
        Assert.Contains("rz-primary", create.ClassList);
        Assert.Contains("rz-variant-filled", create.ClassList);
        Assert.DoesNotContain("is-neutral", real.Find(".zauber-empty-tile").ClassList);
        Assert.Single(real.FindAll("h3"));
        create.Click();
        Assert.Equal(1, created);

        // Only a secondary step (Clear filter): outlined, and the tile neutral
        var cleared = 0;
        var filter = context.Render<AdminEmptyState>(p => p
            .Add(e => e.Icon, "search_off")
            .Add(e => e.Title, "No articles match “stirling prize award”")
            .Add(e => e.SecondaryActionText, "Clear filter")
            .Add(e => e.OnSecondaryAction, () => cleared++));
        var clear = Assert.Single(filter.FindAll("button"));
        Assert.Contains("rz-variant-outlined", clear.ClassList);
        Assert.Contains("is-neutral", filter.Find(".zauber-empty-tile").ClassList);
        clear.Click();
        Assert.Equal(1, cleared);
    }

    [Fact]
    public void Error_state_retry_reloads()
    {
        using var context = NewContext(out var time);
        var host = context.Render<LoadingHost>();

        // In place of the content: the region's name and "could not be loaded", the log line, Retry; role="alert"
        var error = host.Find(".zauber-load-error");
        Assert.Equal("alert", error.GetAttribute("role"));
        Assert.Equal("Recent activity could not be loaded", error.QuerySelector(".zauber-alert-title")!.TextContent.Trim());
        Assert.Equal("The details are in the site's log.", error.QuerySelector(".zauber-load-error-text")!.TextContent.Trim());
        var retry = Assert.Single(error.QuerySelectorAll("button"));
        Assert.Equal("Retry", retry.QuerySelector(".rz-button-text")!.TextContent.Trim());
        Assert.Empty(host.FindAll(".rows"));
        // The region's element reference, as the first render gave it
        var regionId = Region(host).GetAttribute("blazor:elementReference");
        Assert.False(string.IsNullOrEmpty(regionId));

        // Retry loads again: the error goes, the region is busy with its skeleton, and the focus moves to the region
        retry.Click();
        Assert.Equal(1, host.Instance.Loads);
        Assert.Empty(host.FindAll(".zauber-load-error"));
        Assert.Equal("true", Region(host).GetAttribute("aria-busy"));
        Assert.Single(host.FindAll(".zauber-skeleton"));
        var focus = context.JSInterop.VerifyFocusAsyncInvoke();
        Assert.Equal(regionId, ((ElementReference)focus.Arguments[0]!).Id);
        time.Advance(300 * Ms);
        host.WaitForAssertion(() => Assert.Empty(host.FindAll(".zauber-skeleton.is-waiting")));

        // And it loads
        time.Advance(300 * Ms);
        host.InvokeAsync(host.Instance.Loaded);
        host.WaitForAssertion(() => Assert.Single(host.FindAll(".rows")));
        Assert.Equal("false", Region(host).GetAttribute("aria-busy"));

        // No Retry where trying again can't work
        var final = context.Render<AdminLoadError>(p => p.Add(e => e.Title, "The pages under Journal could not be loaded"));
        Assert.Empty(final.FindAll("button"));
        Assert.Equal("The pages under Journal could not be loaded", final.Find(".zauber-alert-title").TextContent.Trim());
    }

    [Fact]
    public async Task Busy_button_is_aria_disabled_and_keeps_focus()
    {
        using var context = NewContext(out var time);
        var runs = 0;
        var save = new TaskCompletionSource<bool>();
        var footer = context.Render<AdminFooterActions>(p => p
            .Add(f => f.SaveAsync, () =>
            {
                runs++;
                return save.Task;
            })
            .Add(f => f.Cancel, () => { }));
        IElement Cancel() => footer.FindAll("button")[0];
        IElement Save() => footer.FindAll("button")[1];

        // Every face it can show is in the button, one visible, so it keeps the width of its longest label
        Assert.Equal(["Save", "Saving…", "Saved"], Save().QuerySelectorAll(".zauber-btn-face .rz-button-text").Select(t => t.TextContent.Trim()));
        Assert.Equal("Save", Face(Save()));

        // Busy at once: aria-busy and aria-disabled, never disabled (nor out of the tab order), so the keyboard focus
        // stays on it; Cancel is disabled while it runs
        var running = Save().ClickAsync(new MouseEventArgs());
        footer.WaitForAssertion(() => Assert.Equal("Saving…", Face(Save())));
        Assert.Equal("true", Save().GetAttribute("aria-busy"));
        Assert.Equal("true", Save().GetAttribute("aria-disabled"));
        Assert.False(Save().HasAttribute("disabled"));
        Assert.NotEqual("-1", Save().GetAttribute("tabindex"));
        Assert.True(Cancel().HasAttribute("disabled"));

        // A click while it runs is ignored
        await Save().ClickAsync(new MouseEventArgs());
        Assert.Equal(1, runs);

        // Saved: a check and "Saved" for 2 s, enabled, then idle (RV-32)
        save.SetResult(true);
        await running;
        footer.WaitForAssertion(() => Assert.Equal("Saved", Face(Save())));
        Assert.Null(Save().GetAttribute("aria-busy"));
        Assert.False(Save().HasAttribute("disabled"));
        Assert.False(Cancel().HasAttribute("disabled"));
        time.Advance(TimeSpan.FromMilliseconds(1999));
        Assert.Equal("Saved", Face(Save()));
        time.Advance(Ms);
        footer.WaitForAssertion(() => Assert.Equal("Save", Face(Save())));

        // A refused or failed save goes straight back to idle, with no success face
        save = new TaskCompletionSource<bool>();
        running = Save().ClickAsync(new MouseEventArgs());
        footer.WaitForAssertion(() => Assert.Equal("Saving…", Face(Save())));
        save.SetResult(false);
        await running;
        footer.WaitForAssertion(() => Assert.Equal("Save", Face(Save())));
        Assert.Null(Save().GetAttribute("aria-busy"));
        Assert.Equal(2, runs);
    }

    private static AdminTestContext NewContext(out ManualTimeProvider time)
    {
        var context = new AdminTestContext();
        time = new ManualTimeProvider();
        context.Services.AddSingleton<TimeProvider>(time);
        return context;
    }

    private static IElement Region<T>(IRenderedComponent<T> component) where T : IComponent => component.Find(".zauber-load-region");

    // The face that shows: the one not marked is-off
    private static string Face(IElement button) =>
        button.QuerySelector(".zauber-btn-face:not(.is-off) .rz-button-text")!.TextContent.Trim();

    /// <summary>A list loaded once, whose sort button loads it again with a load that yields until
    /// <see cref="Loaded"/>.</summary>
    private sealed class ReloadingHost : ComponentBase
    {
        private bool _loading;
        private TaskCompletionSource? _load;

        public void Loaded()
        {
            _load?.SetResult();
        }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<AdminLoadRegion>(0);
            builder.AddComponentParameter(1, nameof(AdminLoadRegion.Name), "Journal");
            builder.AddComponentParameter(2, nameof(AdminLoadRegion.Loading), _loading);
            builder.AddComponentParameter(3, nameof(AdminLoadRegion.ChildContent), (RenderFragment)(rows =>
            {
                rows.OpenElement(0, "button");
                rows.AddAttribute(1, "class", "sort");
                rows.AddAttribute(2, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, SortAsync));
                rows.AddContent(3, "Name");
                rows.CloseElement();
                rows.AddMarkupContent(4, "<p class=\"rows\">Rows</p>");
            }));
            builder.CloseComponent();
        }

        private async Task SortAsync()
        {
            _loading = true;
            _load = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            await _load.Task;
            _loading = false;
        }
    }

    /// <summary>A page whose region's load failed, and that loads again on Retry.</summary>
    private sealed class LoadingHost : ComponentBase
    {
        private bool _loading;
        private bool _failed = true;

        public int Loads { get; private set; }

        public void Loaded()
        {
            _loading = false;
            StateHasChanged();
        }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<AdminLoadRegion>(0);
            builder.AddComponentParameter(1, nameof(AdminLoadRegion.Name), "Recent activity");
            builder.AddComponentParameter(2, nameof(AdminLoadRegion.Loading), _loading);
            builder.AddComponentParameter(3, nameof(AdminLoadRegion.Failed), _failed);
            builder.AddComponentParameter(4, nameof(AdminLoadRegion.OnRetry), EventCallback.Factory.Create(this, Retry));
            builder.AddComponentParameter(5, nameof(AdminLoadRegion.ChildContent),
                (RenderFragment)(rows => rows.AddMarkupContent(0, "<p class=\"rows\">Rows</p>")));
            builder.CloseComponent();
        }

        private void Retry()
        {
            Loads++;
            _loading = true;
            _failed = false;
        }
    }
}
