using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Radzen;
using Radzen.Blazor;
using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The content recycle bin's page (<see cref="RecycleBinList"/>, R3.22; mock-ups <c>admin/p08-g</c>, <c>p08-m</c>,
/// <c>p08-n</c>): its pager, Empty recycle bin and a row opened while the bin loads again. The bin's service answers
/// at once, or holds a call until the test lets it go (a database whose calls yield: SQL Server, PostgreSQL).
/// </summary>
public class RecycleBinListTests
{
    private static readonly TimeSpan Ms = TimeSpan.FromMilliseconds(1);

    // ZA-964: the pager's page turn loads the bin again (not quiet); the region drew its hidden skeleton in place of the
    // rows and the pager for the first 300 ms of a load that yields, so the page number that had the focus went
    [Fact]
    public async Task ZA964_the_bin_s_pager_stays_through_a_page_turn_that_yields()
    {
        using var site = new BinSite(60);
        var bin = site.Render();
        bin.WaitForAssertion(() => Assert.Equal(50, Rows(bin).Count));
        var pager = bin.Find(".zauber-bin-pager .rz-pager");

        var second = site.Hold(p => p.ParentId == null && p.Skip == 50);
        var turned = PageButton(bin, "2").ClickAsync(new MouseEventArgs());
        bin.WaitForAssertion(() => Assert.Equal("true", bin.Find(".zauber-load-region").GetAttribute("aria-busy")));
        Assert.Single(bin.FindAll(".zauber-bin-pager .rz-pager"));
        Assert.Equal(50, Rows(bin).Count);
        Assert.Empty(bin.FindAll(".zauber-skeleton"));
        site.Time.Advance(299 * Ms);
        Assert.Single(bin.FindAll(".zauber-bin-pager .rz-pager"));

        second.SetResult();
        await turned;
        bin.WaitForAssertion(() => Assert.Equal(10, Rows(bin).Count));
        Assert.Single(bin.FindAll(".zauber-bin-pager .rz-pager"));
        Assert.NotNull(pager);
    }

    // ZA-966: Empty recycle bin, confirmed, deleted with no busy state: a second press while the deletes ran asked again
    // and deleted the same items again; when the bin was empty the button went and the focus with it
    [Fact]
    public async Task ZA966_Empty_recycle_bin_is_busy_once_confirmed_ignores_a_second_press_and_gives_the_focus_to_the_region()
    {
        using var site = new BinSite(2);
        var bin = site.Render();
        bin.WaitForAssertion(() => Assert.Equal(2, Rows(bin).Count));
        var empty = bin.Find("[data-zauber-empty-bin]");
        Assert.Null(empty.GetAttribute("aria-busy"));

        // Pressed: the confirm asks, and the button is not busy while it asks
        var pressed = empty.ClickAsync(new MouseEventArgs());
        var dialog = bin.WaitForElement(".rz-dialog.zauber-dlg");
        Assert.Contains("Empty recycle bin?", dialog.TextContent);
        Assert.Null(bin.Find("[data-zauber-empty-bin]").GetAttribute("aria-busy"));

        // Yes: the deletes run (the first held), the button busy, "Emptying…"
        var deleting = site.HoldDelete();
        await Buttons(dialog)[1].ClickAsync(new MouseEventArgs());
        bin.WaitForAssertion(() => Assert.Equal("true", bin.Find("[data-zauber-empty-bin]").GetAttribute("aria-busy")));
        Assert.Equal("true", bin.Find("[data-zauber-empty-bin]").GetAttribute("aria-disabled"));
        Assert.Contains("Emptying…", bin.Find("[data-zauber-empty-bin] .zauber-btn-face:not(.is-off)").TextContent);
        bin.WaitForAssertion(() => Assert.Empty(bin.FindAll(".rz-dialog")));

        // Pressed again while they run: nothing asks
        await bin.Find("[data-zauber-empty-bin]").ClickAsync(new MouseEventArgs());
        Assert.Empty(bin.FindAll(".rz-dialog"));

        deleting.SetResult();
        await pressed;
        bin.WaitForAssertion(() => Assert.Empty(bin.FindAll("[data-zauber-empty-bin]")));
        Assert.Equal(2, site.Deletes);

        // The button that had the focus is gone: the bin's region takes it, when the focus was lost
        var kept = site.Context.JSInterop.Invocations.Single(i => i.Identifier == "zauberRemovalFocus.keep");
        Assert.Equal("zauber-content-bin", kept.Arguments[0]);
        Assert.Equal("zauber-content-bin", bin.Find(".zauber-load-region").GetAttribute("id"));
    }

    // ZA-991: a row opened while the bin loads again (another admin binned a page): its own load ended after the reload
    // had passed it, and the reload, which kept only the rows it read below, closed it
    [Fact]
    public async Task ZA991_a_row_opened_while_the_bin_reloads_stays_open()
    {
        using var site = new BinSite(2, withChildren: true);
        var bin = site.Render();
        bin.WaitForAssertion(() => Assert.Equal(2, Rows(bin).Count));
        var (first, second) = (site.Top[0], site.Top[1]);

        // The second item opened first: the reload reads what is below it again
        await Toggle(bin, second.Name!).ClickAsync(new MouseEventArgs());
        bin.WaitForAssertion(() => Assert.Equal(3, Rows(bin).Count));

        // A change elsewhere: the reload reads the top, passes the first item (closed), and is held on the second's
        var reloadBelowSecond = site.Hold(p => p.ParentId == second.Id);
        var appState = site.Context.Services.GetRequiredService<AppState>();
        var reloading = bin.InvokeAsync(() => appState.NotifyContentChanged(null, "another admin"));

        // Meanwhile the first item is opened, and what is below it comes before the reload ends
        await Toggle(bin, first.Name!).ClickAsync(new MouseEventArgs());
        bin.WaitForAssertion(() => Assert.Equal(4, Rows(bin).Count));

        reloadBelowSecond.SetResult();
        await reloading;
        bin.WaitForAssertion(() => Assert.Equal(4, Rows(bin).Count));
        Assert.Equal("true", Toggle(bin, first.Name!).GetAttribute("aria-expanded"));
        Assert.Equal("true", Toggle(bin, second.Name!).GetAttribute("aria-expanded"));
    }

    private static IReadOnlyList<IElement> Rows(IRenderedComponent<BinHost> bin) => bin.FindAll(".zauber-bin-table tbody tr");

    private static IElement Toggle(IRenderedComponent<BinHost> bin, string name) =>
        bin.FindAll("button.zauber-bin-toggle").Single(b => b.GetAttribute("aria-label")!.Contains(name, StringComparison.Ordinal));

    private static IElement PageButton(IRenderedComponent<BinHost> bin, string number) =>
        bin.FindAll(".zauber-bin-pager .rz-pager a, .zauber-bin-pager .rz-pager button")
            .First(b => b.TextContent.Trim() == number);

    private static IReadOnlyList<IElement> Buttons(IElement dialog) => dialog.QuerySelectorAll(".zauber-dlg-btns button").ToList();

    /// <summary>The bin's page with Radzen's dialog (Empty recycle bin's confirm).</summary>
    internal sealed class BinHost : ComponentBase
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<RadzenDialog>(0);
            builder.CloseComponent();
            builder.OpenComponent<RecycleBinList>(1);
            builder.CloseComponent();
        }
    }

    /// <summary>
    /// A content bin of <c>count</c> items at the top (each with one below it when <c>withChildren</c>), answered by a
    /// content service that can hold a call (<see cref="Hold"/>, <see cref="HoldDelete"/>) until the test lets it go.
    /// </summary>
    private sealed class BinSite : IDisposable
    {
        private readonly Dictionary<Guid, List<Content>> _below = [];
        private readonly List<(Func<ContentTreeLevelParameters, bool> When, TaskCompletionSource Gate)> _holds = [];
        private TaskCompletionSource? _deleteGate;

        public BinSite(int count, bool withChildren = false)
        {
            for (var i = 0; i < count; i++)
            {
                var item = new Content { Name = $"Binned {i + 1:00}", Deleted = true };
                Top.Add(item);
                if (withChildren)
                {
                    _below[item.Id] = [new Content { Name = $"Below {i + 1:00}", ParentId = item.Id, Deleted = true }];
                }
            }

            Context.Services.AddSingleton<TimeProvider>(Time);
            AdminRenderer.AddActionsMenuServices(Context.Services);
            Context.Services.AddSingleton(Fake<IContentService>.Create((method, args) => method.Name switch
            {
                nameof(IContentService.GetContentTreeLevelAsync) => LevelAsync((ContentTreeLevelParameters)args![0]!),
                nameof(IContentService.DeleteContentAsync) => DeleteAsync((DeleteContentParameters)args![0]!),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));
            Context.Services.AddSingleton(Fake<IMembershipService>.Create((method, _) =>
                method.ReturnType == typeof(Task<ZauberCMS.Core.Membership.Models.User?>)
                    ? Task.FromResult<ZauberCMS.Core.Membership.Models.User?>(null)
                    : throw new InvalidOperationException($"{method.Name} was not expected")));
        }

        public AdminTestContext Context { get; } = new();
        public ManualTimeProvider Time { get; } = new();
        public List<Content> Top { get; } = [];
        public int Deletes { get; private set; }

        public IRenderedComponent<BinHost> Render() => Context.Render<BinHost>();

        /// <summary>The next level read that matches waits until the result is set.</summary>
        public TaskCompletionSource Hold(Func<ContentTreeLevelParameters, bool> when)
        {
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _holds.Add((when, gate));
            return gate;
        }

        /// <summary>The next delete waits until the result is set.</summary>
        public TaskCompletionSource HoldDelete() =>
            _deleteGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        private async Task<TreeLevel<Content>> LevelAsync(ContentTreeLevelParameters parameters)
        {
            var hold = _holds.FindIndex(h => h.When(parameters));
            if (hold >= 0)
            {
                var gate = _holds[hold].Gate;
                _holds.RemoveAt(hold);
                await gate.Task;
            }

            var all = parameters.ParentId is { } parent ? _below.GetValueOrDefault(parent) ?? [] : Top;
            var items = all.Skip(parameters.Skip).Take(parameters.Take).ToList();
            return new TreeLevel<Content>
            {
                Items = items,
                TotalItems = all.Count,
                Skip = parameters.Skip,
                IdsWithChildren = items.Where(i => _below.ContainsKey(i.Id)).Select(i => i.Id).ToHashSet()
            };
        }

        private async Task<HandlerResult<Content>> DeleteAsync(DeleteContentParameters parameters)
        {
            if (_deleteGate is { } gate)
            {
                _deleteGate = null;
                await gate.Task;
            }

            Deletes++;
            Top.RemoveAll(i => i.Id == parameters.ContentId);
            return new HandlerResult<Content> { Success = true };
        }

        public void Dispose() => Context.Dispose();
    }
}
