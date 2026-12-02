using System.Net;
using System.Reflection;
using Blazored.Modal;
using Blazored.Modal.Services;
using Bunit;
using HtmlAgilityPack;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Radzen;
using ZauberCMS.Components.Tests.Accessibility;
using ZauberCMS.Components.ContextMenus;
using ZauberCMS.Components.ContextMenus.ContentMenus;
using ZauberCMS.Components.Seo;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Seo.Models;
using ZauberCMS.Core.Shared.Models;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Components.Tests.Seo;

/// <summary>
/// UI redesign R7.5 (C16; mock-up <c>admin/p26-a</c>): the content tree's "SEO checker" opens the checker in a side
/// panel over the page, with the page's name under the title, and runs at once (ZA-1180: <c>RunNow</c> did nothing);
/// every <see cref="ISeoCheck"/> is given the page (ZA-1181: it was given null, so a site's check that read it threw).
/// The checks found are only this test assembly's, so the test runs alone (<see cref="ScannedAssembliesCollection"/>).
/// </summary>
[Collection(ScannedAssembliesCollection.Name)]
public class SeoCheckerTests
{
    private const string Html = "<html><head><title>About us</title></head><body><h1>About us</h1></body></html>";

    [Fact]
    public async Task Panel_passes_the_page_to_checks()
    {
        // The page as the tree gives it (no values), and as it is stored (with them)
        var treeItem = new ContentItem { Id = Guid.NewGuid(), Name = "About us", Url = "about-us", Published = true, ViewComponent = "AboutView" };
        var stored = new ContentItem { Id = treeItem.Id, Name = "About us", Url = "about-us", Published = true, ViewComponent = "AboutView" };
        var contentService = Fake<IContentService>.Create((method, args) => method.Name switch
        {
            nameof(IContentService.GetContentAsync) when args![0] is GetContentParameters { Id: var id } && id == stored.Id =>
                Task.FromResult<ContentItem?>(stored),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        });

        // 1. The tree's item opens the panel: titled "SEO checker" with the page's name under it, the checker given the
        //    stored page, its address, run at once, laid out for a panel
        await using var services = AdminRenderer.CreateServices(s => s.AddRadzenComponents());
        var text = services.GetRequiredService<IStringLocalizer<ZauberText>>();
        var opened = new List<(string Title, ModalParameters Parameters, ModalOptions Options)>();
        var modals = Fake<IModalService>.Create((method, args) =>
        {
            if (method.Name != nameof(IModalService.Show) || args is not [string title, ModalParameters parameters, ModalOptions options])
            {
                throw new InvalidOperationException($"{method.Name} was not expected");
            }

            opened.Add((title, parameters, options));
            return null;
        });
        var menu = new SeoCheckerContextMenu(text, contentService);
        var navigation = services.GetRequiredService<NavigationManager>();
        Assert.True(menu.CanShowContextMenu(TreeContextMenuSource.ArgsFor(treeItem, treeItem.Name, 0, 0)));
        await menu.ContextMenuAction(TreeContextMenuSource.ArgsFor(treeItem, treeItem.Name, 0, 0), new MenuItemEventArgs(),
            navigation, new ContextMenuService(navigation), modals);

        var panel = Assert.Single(opened);
        Assert.Equal("SEO checker", panel.Title);
        Assert.Equal("About us", panel.Options.Subtitle);
        Assert.Equal("query_stats", panel.Options.Icon);
        Assert.Same(stored, panel.Parameters.Get<ContentItem>(nameof(SeoChecker.Content)));
        Assert.True(panel.Parameters.Get<bool>(nameof(SeoChecker.RunNow)));
        Assert.Equal(SeoCheckerLayout.Panel, panel.Parameters.Get<SeoCheckerLayout>(nameof(SeoChecker.Layout)));
        var url = panel.Parameters.Get<string>(nameof(SeoChecker.FullUrl));
        Assert.Equal("https://localhost/about-us", url);

        // 2. The checker, given those, runs as it opens, and each check is given the page
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(PageRecordingCheck).Assembly]);
        ExtensionManager.ClearCaches();
        PageRecordingCheck.Seen.Clear();
        try
        {
            var provider = RenderServices();
            await using var _ = provider;
            await using var renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
            await renderer.RenderAsync<SeoChecker>(new Dictionary<string, object?>
            {
                [nameof(SeoChecker.Content)] = stored,
                [nameof(SeoChecker.FullUrl)] = url,
                [nameof(SeoChecker.RunNow)] = true,
                [nameof(SeoChecker.Layout)] = SeoCheckerLayout.Panel
            });

            var seen = await WaitForAsync(() => PageRecordingCheck.Seen.ToList(), list => list.Count > 0);
            var check = Assert.Single(seen);
            Assert.Same(stored, check.Content);
            Assert.Equal(url, check.Url);
            Assert.Empty(renderer.Errors);

            // The result shows as a health-check row: its status tile and its name, its kind said in words
            var row = await WaitForAsync(() => renderer.Elements().FirstOrDefault(e => e.Name == "li" &&
                e["data-zauber-seo-status"] == "ok"), e => e != null);
            Assert.NotNull(row);
            Assert.Contains(renderer.Elements(), e => e.Name == "strong" && e.Text.Contains(PageRecordingCheck.CheckName));
            // A panel's card title is an h3 under the panel's h2 (guide §6.14)
            Assert.Contains(renderer.Elements(), e => e.Name == "h3" && e.Text.Contains("Results"));
            // Close in the footer
            Assert.Contains(renderer.Elements(), e => e.Name == "button" && e.Text == "Close");
        }
        finally
        {
            AssemblyManager.SetAssemblies(previous);
            ExtensionManager.ClearCaches();
        }
    }

    [Fact]
    public async Task The_page_checker_gives_the_checks_no_page_and_runs_only_when_asked()
    {
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(PageRecordingCheck).Assembly]);
        ExtensionManager.ClearCaches();
        PageRecordingCheck.Seen.Clear();
        try
        {
            var provider = RenderServices();
            await using var _ = provider;
            await using var renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
            await renderer.RenderAsync<SeoChecker>(new Dictionary<string, object?>
            {
                [nameof(SeoChecker.FullUrl)] = "https://example.test/"
            });

            // Not run: no RunNow; no results card yet (p23-a)
            await Task.Delay(100, Xunit.TestContext.Current.CancellationToken);
            Assert.Empty(PageRecordingCheck.Seen);
            Assert.DoesNotContain(renderer.Elements(), e => e.Name == "h2" && e.Text.Contains("Results"));

            // Run SEO checks: the check is given no page (ISeoCheck's content is null on the page checker)
            var run = renderer.Elements().Single(e => e.Name == "button" && e.Attributes.ContainsKey("data-zauber-seo-run"));
            await renderer.RaiseAsync(run, "onclick", new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
            var seen = await WaitForAsync(() => PageRecordingCheck.Seen.ToList(), list => list.Count > 0);
            Assert.Null(Assert.Single(seen).Content);
            await WaitForAsync(() => renderer.Elements().Any(e => e.Name == "h2" && e.Text.Contains("Results")), shown => shown);
        }
        finally
        {
            AssemblyManager.SetAssemblies(previous);
            ExtensionManager.ClearCaches();
        }
    }

    [Fact]
    public async Task While_it_runs_Run_is_busy_with_Stop_beside_it_and_Stop_says_so()
    {
        // p23-b: the results so far, a skeleton row for the next check, Run busy and Stop beside it
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(PageRecordingCheck).Assembly]);
        ExtensionManager.ClearCaches();
        PageRecordingCheck.Seen.Clear();
        GateCheck.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            var provider = RenderServices();
            await using var _ = provider;
            await using var renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
            await renderer.RenderAsync<SeoChecker>(new Dictionary<string, object?>
            {
                [nameof(SeoChecker.FullUrl)] = "https://example.test/",
                [nameof(SeoChecker.RunNow)] = true
            });

            var loading = await WaitForAsync(() => renderer.Elements().Any(e => e.Name == "li" && e["class"]?.Contains("is-loading") == true),
                shown => shown);
            Assert.True(loading);
            var run = renderer.Elements().Single(e => e.Name == "button" && e.Attributes.ContainsKey("data-zauber-seo-run"));
            Assert.Equal("true", run["aria-busy"]);
            Assert.Equal("true", run["aria-disabled"]);
            Assert.Equal("true", renderer.Elements().Single(e => e.Name == "ul" && e.Attributes.ContainsKey("data-zauber-seo-results"))["aria-busy"]);
            Assert.Contains(renderer.Elements(), e => e.Name == "strong" && e.Text.Contains(PageRecordingCheck.CheckName));
            var stop = renderer.Elements().Single(e => e.Name == "button" && e.Attributes.ContainsKey("data-zauber-seo-stop"));

            // Stop: the information notice, the results so far kept, Run idle again and Stop gone
            await renderer.RaiseAsync(stop, "onclick", new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
            var said = await WaitForAsync(() => renderer.Elements().FirstOrDefault(e => e.Text == "The checks were stopped."),
                e => e != null);
            Assert.NotNull(said);
            Assert.Contains(renderer.Elements(), e => e.Name == "div" && e["class"]?.Contains("zauber-alert-info") == true);
            Assert.DoesNotContain(renderer.Elements(), e => e.Name == "button" && e.Attributes.ContainsKey("data-zauber-seo-stop"));
            Assert.DoesNotContain(renderer.Elements(), e => e.Name == "li" && e["class"]?.Contains("is-loading") == true);
            Assert.Null(renderer.Elements().Single(e => e.Name == "button" && e.Attributes.ContainsKey("data-zauber-seo-run"))["aria-busy"]);
            Assert.Contains(renderer.Elements(), e => e.Name == "strong" && e.Text.Contains(PageRecordingCheck.CheckName));
        }
        finally
        {
            GateCheck.Gate.TrySetResult();
            GateCheck.Gate = null;
            AssemblyManager.SetAssemblies(previous);
            ExtensionManager.ClearCaches();
        }
    }

    // ZA-1218: Stop is drawn only while the checks run; pressing it, or the run ending while it had the focus, removed
    // the focused button and the focus fell to the page or the panel. Run takes it then; a run that ends with the focus
    // elsewhere moves nothing
    [Theory]
    [InlineData("stop")]
    [InlineData("finish with the focus on Stop")]
    [InlineData("finish with the focus elsewhere")]
    public async Task ZA1218_run_takes_the_focus_when_stop_goes_with_it(string how)
    {
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(PageRecordingCheck).Assembly]);
        ExtensionManager.ClearCaches();
        GateCheck.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            using var context = new AdminTestContext();
            context.Services.AddSingleton<ExtensionManager>();
            context.Services.AddSingleton(Fake<IHttpClientFactory>.Create((method, _) => method.Name == nameof(IHttpClientFactory.CreateClient)
                ? new HttpClient(new PageHandler())
                : throw new InvalidOperationException($"{method.Name} was not expected")));
            var checker = context.Render<SeoChecker>(p => p
                .Add(c => c.FullUrl, "https://example.test/")
                .Add(c => c.RunNow, true));
            var stop = checker.WaitForElement("button[data-zauber-seo-stop]");
            if (how != "finish with the focus elsewhere")
            {
                // Tab reaches Stop
                await checker.Find("span.zauber-seo-stop").TriggerEventAsync("onfocusin", new Microsoft.AspNetCore.Components.Web.FocusEventArgs());
            }

            var focusedBefore = context.JSInterop.Invocations.Count(i => i.Identifier.EndsWith(".focus", StringComparison.Ordinal));
            if (how == "stop")
            {
                await stop.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
            }
            else
            {
                GateCheck.Gate.SetResult();
            }

            checker.WaitForAssertion(() => Assert.Empty(checker.FindAll("button[data-zauber-seo-stop]")));
            var focused = context.JSInterop.Invocations.Where(i => i.Identifier.EndsWith(".focus", StringComparison.Ordinal)).Skip(focusedBefore).ToList();
            if (how == "finish with the focus elsewhere")
            {
                Assert.Empty(focused);
            }
            else
            {
                // Run, beside where Stop was
                var run = checker.FindComponents<Radzen.Blazor.RadzenButton>()
                    .Single(b => b.Instance.Attributes?.ContainsKey("data-zauber-seo-run") == true).Instance;
                Assert.Equal(run.Element.Id, ((ElementReference)Assert.Single(focused).Arguments[0]!).Id);
            }
        }
        finally
        {
            GateCheck.Gate.TrySetResult();
            GateCheck.Gate = null;
            AssemblyManager.SetAssemblies(previous);
            ExtensionManager.ClearCaches();
        }
    }

    [Fact]
    public async Task An_address_without_its_scheme_is_refused_under_the_box()
    {
        var provider = RenderServices();
        await using var _ = provider;
        await using var renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        await renderer.RenderAsync<SeoChecker>(new Dictionary<string, object?>
        {
            [nameof(SeoChecker.FullUrl)] = "example.test/about"
        });

        var run = renderer.Elements().Single(e => e.Name == "button" && e.Attributes.ContainsKey("data-zauber-seo-run"));
        await renderer.RaiseAsync(run, "onclick", new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // p23-e: the field's error, the box aria-invalid and described by it; no notice, no results
        var box = renderer.Elements().Single(e => e.Name == "input" && e["inputmode"] == "url");
        Assert.Equal("true", box["aria-invalid"]);
        var message = renderer.Elements().Single(e => e.Name == "div" && e["class"] == "zauber-field-message");
        Assert.Contains(message["id"]!, box["aria-describedby"]!);
        Assert.Contains(renderer.Elements(), e => e.Name == "span" &&
                                                  e.Text == "Enter the full address of the page, starting with http:// or https://");
        Assert.DoesNotContain(renderer.Elements(), e => e["role"] == "alert");
        Assert.DoesNotContain(renderer.Elements(), e => e.Name == "ul" && e.Attributes.ContainsKey("data-zauber-seo-results"));
    }

    [Theory]
    [InlineData(AlertType.Success, "ok", "check")]
    [InlineData(AlertType.Warning, "warn", "priority_high")]
    [InlineData(AlertType.Error, "err", "close")]
    [InlineData(AlertType.Info, "info", "info_i")]
    public void A_result_s_kind_is_its_tile_s_tone_and_icon(AlertType kind, string tone, string icon) =>
        Assert.Equal((tone, icon), SeoChecker.StatusOf(kind));

    private static ServiceProvider RenderServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IJSRuntime, NoJs>();
        services.AddSingleton<NavigationManager, LockableNavigationManager>();
        services.AddRadzenComponents();
        AdminRenderer.AddImportedServices(services);
        services.AddSingleton<ExtensionManager>();
        services.AddSingleton(Fake<IHttpClientFactory>.Create((method, _) => method.Name == nameof(IHttpClientFactory.CreateClient)
            ? new HttpClient(new PageHandler())
            : throw new InvalidOperationException($"{method.Name} was not expected")));
        return services.BuildServiceProvider();
    }

    private static async Task<T> WaitForAsync<T>(Func<T> read, Func<T, bool> done)
    {
        for (var i = 0; i < 100; i++)
        {
            var value = read();
            if (done(value))
            {
                return value;
            }

            await Task.Delay(50, Xunit.TestContext.Current.CancellationToken);
        }

        return read();
    }

    private sealed class PageHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Html) });
    }

    private sealed class NoJs : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => default;
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => default;
    }
}

/// <summary>A site's own SEO check, found by discovery (public): it records the page and address it is given.</summary>
public sealed class PageRecordingCheck : ISeoCheck
{
    public const string CheckName = "Recording check";

    internal static readonly List<(string Url, ContentItem? Content)> Seen = [];

    public string Name => CheckName;

    public int SortOrder => 0;

    public Task<SeoCheckResult> Check(string url, HtmlDocument document, ContentItem content)
    {
        lock (Seen)
        {
            Seen.Add((url, content));
        }

        var result = new SeoCheckResult(Name);
        result.Items.Add(new SeoCheckResultItem { Status = AlertType.Success, DefaultMessage = "Seen" });
        return Task.FromResult(result);
    }
}

/// <summary>A site's own SEO check that waits, while a test holds its gate, so the run can be seen running.</summary>
public sealed class GateCheck : ISeoCheck
{
    internal static TaskCompletionSource? Gate;

    public string Name => "Gate check";

    public int SortOrder => 1;

    public Task<SeoCheckResult> Check(string url, HtmlDocument document, ContentItem content) =>
        Check(url, document, content, CancellationToken.None);

    public async Task<SeoCheckResult> Check(string url, HtmlDocument document, ContentItem content,
        CancellationToken cancellationToken)
    {
        if (Gate is { } gate)
        {
            await gate.Task.WaitAsync(cancellationToken);
        }

        var result = new SeoCheckResult(Name);
        result.Items.Add(new SeoCheckResultItem { Status = AlertType.Success, DefaultMessage = "Passed" });
        return result;
    }
}
