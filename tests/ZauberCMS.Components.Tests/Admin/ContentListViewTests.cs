using AngleSharp.Dom;
using Blazored.Modal.Services;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Radzen;
using Radzen.Blazor;
using ZauberCMS.Components.Admin.ContentSection;
using ZauberCMS.Components.Shared;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The list view (<see cref="ContentListView"/>, R3.16, C09; mock-ups <c>screens-05-12/s09-a</c>, <c>s12-b</c>): a
/// sort whose load yields, and a row's Move to recycle bin that fails.
/// </summary>
public class ContentListViewTests
{
    // ZA-964: the sort header's load yields (SQL Server, PostgreSQL): the rows and the header that had the focus stay
    // for the first 300 ms, where the region drew its hidden skeleton in their place
    [Fact]
    public async Task ZA964_a_sort_whose_load_yields_keeps_the_rows_and_the_header()
    {
        using var site = new ListSite();
        var list = site.Render();
        list.WaitForAssertion(() => Assert.Equal(2, Rows(list).Count));

        var sorting = site.HoldNextLoad();
        var sorted = SortButton(list, "Name").ClickAsync(new MouseEventArgs());
        list.WaitForAssertion(() => Assert.Equal("true", list.Find(".zauber-load-region").GetAttribute("aria-busy")));
        Assert.Equal(2, Rows(list).Count);
        Assert.NotNull(SortButton(list, "Name"));
        site.Time.Advance(TimeSpan.FromMilliseconds(299));
        Assert.Equal(2, Rows(list).Count);

        sorting.SetResult();
        await sorted;
        list.WaitForAssertion(() => Assert.Equal("ascending", SortButton(list, "Name").ParentElement!.GetAttribute("aria-sort")));
        Assert.Equal(2, Rows(list).Count);
    }

    // ZA-965: the row's Move to recycle bin runs from the menu's callback, which nothing awaited: a service that threw
    // (the database down, a save hook) was neither logged with the page nor said, and the row stayed
    [Fact]
    public async Task ZA965_a_move_to_the_recycle_bin_that_throws_is_logged_and_said()
    {
        using var site = new ListSite(deleteThrows: true);
        var list = site.Render();
        list.WaitForAssertion(() => Assert.Equal(2, Rows(list).Count));

        await list.Find("button[aria-label='Actions for Lime plaster']").ClickAsync(new MouseEventArgs());
        await list.FindAll(".zauber-action-menu .rz-navigation-item")
            .Single(li => li.QuerySelector(".rz-navigation-item-text")!.TextContent.Trim() == "Move to recycle bin")
            .QuerySelector(".rz-navigation-item-wrapper")!.ClickAsync(new MouseEventArgs());
        var dialog = list.WaitForElement(".rz-dialog.zauber-dlg");
        await dialog.QuerySelectorAll(".zauber-dlg-btns button")[1].ClickAsync(new MouseEventArgs());

        var notifications = site.Context.Services.GetRequiredService<NotificationService>();
        list.WaitForAssertion(() => Assert.Contains(notifications.Messages,
            m => m.Severity == NotificationSeverity.Error && m.Summary == "Action failed"));
        Assert.Contains(site.Logged, entry => entry.Level == LogLevel.Error && entry.Exception is InvalidOperationException);
        Assert.Equal(2, Rows(list).Count);
    }

    // ZA-1217: a page under the list changed elsewhere (the tree, the page's own Actions) after "Show N more" loaded one
    // page again from the first row shown, so the rows Show more added went, and the focus with them
    [Fact]
    public async Task ZA1217_a_change_after_show_more_keeps_the_rows_it_added()
    {
        using var site = new ListSite(rows: 45);
        var list = site.Render();
        list.WaitForAssertion(() => Assert.Equal(20, StackRows(list).Count));
        await list.Find(".zauber-list-more button").ClickAsync(new MouseEventArgs());
        list.WaitForAssertion(() => Assert.Equal(40, StackRows(list).Count));

        await list.InvokeAsync(() => site.Context.Services.GetRequiredService<ZauberCMS.Core.Shared.AppState>()
            .NotifyContentChanged(site.Child(30), "someone"));

        // Loaded again, every page shown
        list.WaitForAssertion(() => Assert.Equal(40, site.Takes[^1]));
        Assert.Equal(40, StackRows(list).Count);
        Assert.Contains("Show 5 more", list.Find(".zauber-list-more button").TextContent, StringComparison.Ordinal);
    }

    private static IReadOnlyList<IElement> StackRows(IRenderedComponent<ListHost> list) => list.FindAll("ul.zauber-list-stack > li");

    private static IReadOnlyList<IElement> Rows(IRenderedComponent<ListHost> list) => list.FindAll(".zauber-list-table tbody tr");

    private static IElement SortButton(IRenderedComponent<ListHost> list, string column) =>
        list.FindAll("button.zauber-list-sort").Single(b => b.TextContent.Trim().StartsWith(column, StringComparison.Ordinal));

    /// <summary>The list view with Radzen's dialog and the layout's context menu.</summary>
    internal sealed class ListHost : ComponentBase
    {
        [Parameter] public Guid PageId { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<RadzenDialog>(0);
            builder.CloseComponent();
            builder.OpenComponent<AdminContextMenu>(1);
            builder.CloseComponent();
            builder.OpenComponent<ContentListView>(2);
            builder.AddComponentParameter(3, nameof(ContentListView.ContentId), PageId);
            builder.AddComponentParameter(4, nameof(ContentListView.Content), new Content { Id = PageId, Name = "Journal" });
            builder.CloseComponent();
        }
    }

    /// <summary>A list of two pages whose loads can be held (<see cref="HoldNextLoad"/>), and whose move to the bin
    /// can throw.</summary>
    private sealed class ListSite : IDisposable
    {
        private readonly Guid _pageId = Guid.NewGuid();
        private readonly List<Content> _rows;
        private TaskCompletionSource? _hold;

        public ListSite(bool deleteThrows = false, int rows = 0)
        {
            _rows = rows > 0
                ? Enumerable.Range(1, rows).Select(i => new Content { Name = $"Page {i:00}", ParentId = _pageId, Published = true }).ToList()
                :
                [
                    new Content { Name = "Lime plaster", ParentId = _pageId, Published = true },
                    new Content { Name = "Sash windows", ParentId = _pageId, Published = true }
                ];
            Context.Services.AddSingleton<TimeProvider>(Time);
            Context.Services.AddSingleton<ILoggerProvider>(new RecordingLoggerProvider(Logged));
            AdminRenderer.AddActionsMenuServices(Context.Services);
            Context.Services.AddSingleton(Fake<IModalService>.Create((method, _) =>
                throw new InvalidOperationException($"{method.Name} was not expected")));
            Context.Services.AddSingleton(Fake<IContentService>.Create((method, args) => method.Name switch
            {
                nameof(IContentService.GetDataGridContentAsync) => LoadAsync((DataGridContentParameters)args![0]!),
                nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(new PaginatedList<ContentType>()),
                nameof(IContentService.GetContentAsync) => Task.FromResult<Content?>(null),
                nameof(IContentService.DeleteContentAsync) when deleteThrows =>
                    Task.FromException<HandlerResult<Content>>(new InvalidOperationException("The database is down")),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));
        }

        public AdminTestContext Context { get; } = new();
        public ManualTimeProvider Time { get; } = new();
        public List<(LogLevel Level, Exception? Exception)> Logged { get; } = [];

        public IRenderedComponent<ListHost> Render() => Context.Render<ListHost>(p => p.Add(h => h.PageId, _pageId));

        /// <summary>How many rows each load asked for, in order.</summary>
        public List<int> Takes { get; } = [];

        public Content Child(int number) => _rows[number - 1];

        public TaskCompletionSource HoldNextLoad() =>
            _hold = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        private async Task<DataGridResult<Content>> LoadAsync(DataGridContentParameters parameters)
        {
            Takes.Add(parameters.Take);
            if (_hold is { } hold)
            {
                _hold = null;
                await hold.Task;
            }

            return new DataGridResult<Content> { Items = _rows.Skip(parameters.Skip).Take(parameters.Take).ToList(), Count = _rows.Count };
        }

        public void Dispose() => Context.Dispose();
    }

    private sealed class RecordingLoggerProvider(List<(LogLevel Level, Exception? Exception)> logged) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => new Logger(logged);

        public void Dispose()
        {
        }

        private sealed class Logger(List<(LogLevel Level, Exception? Exception)> logged) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                lock (logged)
                {
                    logged.Add((logLevel, exception));
                }
            }
        }
    }
}
