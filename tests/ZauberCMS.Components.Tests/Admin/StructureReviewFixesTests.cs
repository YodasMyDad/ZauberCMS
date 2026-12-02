using System.Security.Claims;
using Blazored.Modal;
using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Radzen;
using ZauberCMS.Components.Admin.StructureSection;
using ZauberCMS.Components.ContextMenus;
using ZauberCMS.Components.ContextMenus.SectionNavGroups;
using ZauberCMS.Components.ContextMenus.Structure;
using ZauberCMS.Components.Shared;
using ZauberCMS.Components.Tests.Editors;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Services;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The P5 review's Structure findings that the browser need not show (lane p5f): Move, Create folder and Import ask
/// whether the user may open Structure at the write, as Delete and Export do (ZA-1281).
/// </summary>
public class StructureReviewFixesTests
{
    // ---- ZA-1281: Move, Create folder and Import ask Structure access at the write ----

    [Fact]
    public async Task ZA1281_the_menus_refuse_a_user_who_may_not_open_structure_before_any_panel()
    {
        var access = Access(_ => false);
        var opened = new List<string>();
        var modals = Fake<IModalService>.Create((method, _) =>
        {
            opened.Add(method.Name);
            return Fake<IModalReference>.Create((_, _) => null);
        });
        var notifications = new NotificationService();
        var folder = new ContentType { Name = "Shared", IsFolder = true };

        await new MoveContentTypeContextMenu(Text, access, new SignedIn(), notifications)
            .ContextMenuAction(TreeContextMenuSource.ArgsFor(folder, null, 0, 0), new MenuItemEventArgs(), null!,
                new ContextMenuService(null), modals);
        await new CreateContentTypeFolderContextMenu(Text, access, new SignedIn(), notifications)
            .ContextMenuAction(TreeContextMenuSource.ArgsFor(folder, null, 0, 0), new MenuItemEventArgs(), null!,
                new ContextMenuService(null), modals);

        // As Delete and Export: a plugin page may show the Structure trees' items to anyone (D27)
        Assert.Empty(opened);
        Assert.Equal([("Action failed", "You cannot move types: you may not open Structure."),
                ("Action failed", "You cannot create folders: you may not open Structure.")],
            notifications.Messages.Select(m => (m.Summary, m.Detail)));
    }

    [Fact]
    public async Task ZA1281_a_move_whose_access_goes_while_its_panel_is_open_moves_nothing()
    {
        var (access, asked) = AllowedThenRefused();
        await using var site = await PanelSite.CreateAsync(access);
        var item = new ContentType { Name = "Article", Alias = "article" };

        var action = site.Renderer.Dispatcher.InvokeAsync(() => new MoveContentTypeContextMenu(Text, access,
                site.Services.GetRequiredService<AuthenticationStateProvider>(), site.Notifications)
            .ContextMenuAction(TreeContextMenuSource.ArgsFor(item, null, 0, 0), new MenuItemEventArgs(), null!,
                new ContextMenuService(null), site.Services.GetRequiredService<IModalService>()));
        var topLevel = await PanelSite.WaitForAsync(() => site.Renderer.Elements()
            .FirstOrDefault(e => e.Name == "button" && e.Text.Contains("The top level", StringComparison.Ordinal)));
        Assert.Single(asked);

        // The role loses Structure while the panel is open; the editor chooses the top level and presses Move
        await site.Renderer.RaiseAsync(topLevel!, "onclick", new MouseEventArgs());
        await site.Renderer.RaiseAsync(site.Renderer.Elements().Single(e => e.Name == "form"), "onsubmit", EventArgs.Empty);
        await action.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(2, asked.Count);
        Assert.DoesNotContain(nameof(IContentService.SaveContentTypeAsync), site.Calls);
        Assert.Equal([("Action failed", "You cannot move types: you may not open Structure.")],
            site.Notifications.Messages.Select(m => (m.Summary, m.Detail)));
    }

    [Fact]
    public async Task ZA1281_a_folder_whose_access_goes_while_its_panel_is_open_is_not_created()
    {
        var (access, asked) = AllowedThenRefused();
        await using var site = await PanelSite.CreateAsync(access);
        var parent = new ContentType { Name = "Shared", IsFolder = true };

        var action = site.Renderer.Dispatcher.InvokeAsync(() => new CreateContentTypeFolderContextMenu(Text, access,
                site.Services.GetRequiredService<AuthenticationStateProvider>(), site.Notifications)
            .ContextMenuAction(TreeContextMenuSource.ArgsFor(parent, null, 0, 0), new MenuItemEventArgs(), null!,
                new ContextMenuService(null), site.Services.GetRequiredService<IModalService>()));
        var box = await PanelSite.WaitForAsync(() => site.Renderer.Elements()
            .FirstOrDefault(e => e.Name == "input" && e["name"] == "createTypeFolderName"));
        Assert.Single(asked);

        await site.Renderer.RaiseAsync(box!, "onchange", new ChangeEventArgs { Value = "Landing pages" });
        await site.Renderer.RaiseAsync(site.Renderer.Elements().Single(e => e.Name == "form"), "onsubmit", EventArgs.Empty);
        await action.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(2, asked.Count);
        Assert.DoesNotContain(nameof(IContentService.SaveContentTypeAsync), site.Calls);
        Assert.Equal([("Action failed", "You cannot create folders: you may not open Structure.")],
            site.Notifications.Messages.Select(m => (m.Summary, m.Detail)));
    }

    [Fact]
    public async Task ZA1281_an_import_whose_access_goes_while_its_panel_is_open_imports_nothing()
    {
        // The caption's Import… is in the Structure sidebar only: the panel asks once, at the write
        var access = Access(_ => false);
        await using var site = await PanelSite.CreateAsync(access);

        var action = site.Renderer.Dispatcher.InvokeAsync(() => new ImportContentTypeNavMenu(Text)
            .ContextMenuAction(new MenuItemEventArgs(), null!, new ContextMenuService(null), site.Services.GetRequiredService<IModalService>()));
        var input = await PanelSite.WaitForAsync(() => site.Renderer.Components<InputFile>().FirstOrDefault());
        var package = System.Text.Json.JsonSerializer.Serialize(new ContentTypePackage
        {
            Type = new ContentTypeExport { Name = "Event", Alias = "event" }
        });
        await site.Renderer.Dispatcher.InvokeAsync(() => input!.OnChange.InvokeAsync(
            new InputFileChangeEventArgs([new TextFile("event.json", package)])));
        await site.Renderer.RaiseAsync(site.Button("Import"), "onclick", new MouseEventArgs());
        await action.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);

        Assert.DoesNotContain(nameof(IContentService.ImportContentTypeAsync), site.Calls);
        Assert.Equal([("Action failed", "You cannot import types: you may not open Structure.")],
            site.Notifications.Messages.Select(m => (m.Summary, m.Detail)));
    }

    // ---- ZA-1288: a composition's Used by is read again only for a type that uses it, or was listed ----

    [Fact]
    public async Task ZA1288_a_compositions_used_by_is_read_again_only_for_a_type_that_uses_it_or_was_listed()
    {
        var seo = new ContentType { Name = "SEO", Alias = "seo", IsComposition = true };
        var article = new ContentType { Name = "Article", Alias = "article", CompositionIds = [seo.Id] };
        var other = new ContentType { Name = "Other", Alias = "other" };
        await using var site = await TypePageSite.CreateAsync([seo, article, other], seo);
        Assert.Equal(1, site.UsedByReads(seo.Id));

        // Any other type's save: its block walk is not cheap, and the list can't have changed (it was read for every one)
        await site.ChangedAsync(other);
        Assert.Equal(1, site.UsedByReads(seo.Id));

        // A type that uses it, then one listed that no longer does
        await site.ChangedAsync(article);
        Assert.Equal(2, site.UsedByReads(seo.Id));
        await site.ChangedAsync(new ContentType { Id = article.Id, Name = "Article", Alias = "article" });
        Assert.Equal(3, site.UsedByReads(seo.Id));
    }

    // ---- ZA-1286: a read that ends after another type opened, or after an edit, is not taken ----

    [Fact]
    public async Task ZA1286_a_used_by_read_that_ends_after_another_composition_opened_is_not_shown_there()
    {
        var seo = new ContentType { Name = "SEO", Alias = "seo", IsComposition = true };
        var hero = new ContentType { Name = "Hero", Alias = "hero", IsComposition = true };
        var article = new ContentType { Name = "Article", Alias = "article", CompositionIds = [seo.Id] };
        var news = new ContentType { Name = "News", Alias = "news", CompositionIds = [seo.Id] };
        var landing = new ContentType { Name = "Landing", Alias = "landing", CompositionIds = [hero.Id] };
        await using var site = await TypePageSite.CreateAsync([seo, hero, article, news, landing], seo);

        // SEO's list is read again (a type that uses it was saved) and held; Hero opens in the same page meanwhile
        var held = site.Hold(q => q.UsingCompositionId == seo.Id);
        var change = site.ChangedAsync(article);
        await site.OpenAsync(hero.Id);
        Assert.Contains(site.Renderer.Elements(), e => e.Text == "Used by one content type");

        held.SetResult(new PaginatedList<ContentType> { Items = [article, news] });
        await change;

        // Hero's page still counts Hero's types, not SEO's two
        Assert.DoesNotContain(site.Renderer.Elements(), e => e.Text == "Used by 2 content types");
        Assert.Contains(site.Renderer.Elements(), e => e.Text == "Used by one content type");
    }

    [Fact]
    public async Task ZA1286_an_edit_made_while_a_composition_is_read_again_is_not_remembered_as_saved()
    {
        var seo = new ContentType { Name = "SEO", Alias = "seo", IsComposition = true };
        var article = new ContentType { Name = "Article", Alias = "article", CompositionIds = [seo.Id] };
        await using var site = await TypePageSite.CreateAsync([seo, article], article);

        // SEO is saved elsewhere; while the page reads the compositions again the editor renames the type
        var held = site.Hold(q => q.OnlyCompositions);
        var change = site.ChangedAsync(seo);
        await site.Renderer.RaiseAsync(site.NameBox(), "onchange", new ChangeEventArgs { Value = "My edit" });
        held.SetResult(new PaginatedList<ContentType> { Items = [TypePageSite.Copy(seo)] });
        await change;

        // The page still has that edit unsaved: a change to the type made elsewhere now keeps it and says so, where a
        // page thought clean would have shown the stored type and dropped the edit
        site.Stored(article.Id).Description = "Changed elsewhere";
        await site.ChangedAsync(site.Stored(article.Id));

        Assert.Equal("My edit", site.NameBox()["value"]);
        Assert.Contains(site.Renderer.Elements(), e => e.Text.Contains("after you opened it", StringComparison.Ordinal));
    }

    // ---- The ZA-1195 test's race (recorded with ZA-1293): an edit typed while a save runs ----

    [Fact]
    public async Task ZA1293_a_name_typed_while_the_save_runs_stays_unsaved()
    {
        var article = new ContentType { Name = "Article", Alias = "article", Tabs = [new Tab { Name = "Content", SortOrder = 1 }] };
        await using var site = await TypePageSite.CreateAsync([article], article);

        // Save, held at the service; the editor goes on typing in the name box meanwhile
        var save = site.HoldSave();
        var submit = site.Renderer.RaiseAsync(site.Renderer.Elements().First(e => e.Name == "form"), "onsubmit", EventArgs.Empty);
        await PanelSite.WaitForAsync(() => site.SaveCalled ? "called" : null);
        await site.Renderer.RaiseAsync(site.NameBox(), "onchange", new ChangeEventArgs { Value = "My edit" });
        save.SetResult(new HandlerResult<ContentType> { Success = true });
        await submit.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);

        // The name typed is not what was stored, so it is still an unsaved change: a change made elsewhere keeps it and
        // says so, where a page that took it for saved showed the stored type and dropped it
        site.Stored(article.Id).Description = "Changed elsewhere";
        await site.ChangedAsync(site.Stored(article.Id));

        Assert.Equal("My edit", site.NameBox()["value"]);
        Assert.Contains(site.Renderer.Elements(), e => e.Text.Contains("after you opened it", StringComparison.Ordinal));
    }

    // ---- ZA-1297: the data source drop-down is described by the source's help only when the help is drawn ----

    [Fact]
    public void ZA1297_the_data_source_is_described_by_its_help_only_when_the_help_is_drawn()
    {
        var source = EditorPanelFixesTests.Source("Editors/Settings/ListPropertySettings.razor");

        // One condition for both: a plugin's source with no description named an id nothing had (an invalid reference)
        Assert.Contains("aria-describedby=\"@(HasHelp(source) ? \"listSettingsDataSourceHelp\" : null)\"", source, StringComparison.Ordinal);
        Assert.Contains("@if (HasHelp(source))", source, StringComparison.Ordinal);
        Assert.Contains("id=\"listSettingsDataSourceHelp\"", source, StringComparison.Ordinal);
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Count(source, "listSettingsDataSourceHelp"));
    }

    // Helpers -----------------------------------------------------------------------------------------------------

    /// <summary>The type page over types the test gives, whose reads it can hold.</summary>
    private sealed class TypePageSite : IAsyncDisposable
    {
        private readonly ServiceProvider _provider;
        private readonly Dictionary<Guid, ContentType> _types;
        private readonly Dictionary<Guid, int> _usedByReads = [];
        private readonly List<(Func<QueryContentTypesParameters, bool> When, TaskCompletionSource<PaginatedList<ContentType>> Result)> _held = [];
        private ContentTypeEditor _page = null!;

        private TypePageSite(ServiceProvider provider, Dictionary<Guid, ContentType> types)
        {
            _provider = provider;
            _types = types;
            Renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        }

        public InteractiveRenderer Renderer { get; }

        public int UsedByReads(Guid compositionId) => _usedByReads.GetValueOrDefault(compositionId);

        private TaskCompletionSource<HandlerResult<ContentType>>? _heldSave;

        public bool SaveCalled { get; private set; }

        /// <summary>The next save stores the type as it is sent, and answers when the test says.</summary>
        public TaskCompletionSource<HandlerResult<ContentType>> HoldSave() =>
            _heldSave = new TaskCompletionSource<HandlerResult<ContentType>>(TaskCreationOptions.RunContinuationsAsynchronously);

        private Task<HandlerResult<ContentType>> Save(SaveContentTypeParameters parameters)
        {
            if (parameters.ImpactOnly || parameters.ContentType == null)
            {
                return Task.FromResult(new HandlerResult<ContentType> { Success = true });
            }

            _types[parameters.ContentType.Id] = Copy(parameters.ContentType);
            SaveCalled = true;
            return Interlocked.Exchange(ref _heldSave, null)?.Task ??
                   Task.FromResult(new HandlerResult<ContentType> { Success = true });
        }

        private Task<ContentType?> Read(GetContentTypeParameters parameters) =>
            Task.FromResult(_types.TryGetValue(parameters.Id, out var stored) ? Copy(stored) : null);

        public ContentType Stored(Guid id) => _types[id];

        public RenderedElement NameBox() => Renderer.Elements().Single(e => e.Name == "input" && e["name"] == "Name");

        /// <summary>The next read that <paramref name="when"/> matches waits for the result the test gives.</summary>
        public TaskCompletionSource<PaginatedList<ContentType>> Hold(Func<QueryContentTypesParameters, bool> when)
        {
            var result = new TaskCompletionSource<PaginatedList<ContentType>>(TaskCreationOptions.RunContinuationsAsynchronously);
            lock (_held)
            {
                _held.Add((when, result));
            }

            return result;
        }

        // A type saved elsewhere, as another person's save tells every circuit
        public Task ChangedAsync(ContentType type) =>
            _provider.GetRequiredService<AppState>().NotifyContentTypeChanged(type, "someone");

        // Another type opened in the same page, as the tree does
        public Task OpenAsync(Guid id) => Renderer.Dispatcher.InvokeAsync(() => _page.SetParametersAsync(
            ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(ContentTypeEditor.ContentTypeId)] = id })));

        public static async Task<TypePageSite> CreateAsync(ContentType[] types, ContentType open)
        {
            TypePageSite? site = null;
            var content = Fake<IContentService>.Create((method, args) => method.Name switch
            {
                // A copy each time, as a read from the database is
                nameof(IContentService.GetContentTypeAsync) => site!.Read((GetContentTypeParameters)args![0]!),
                // A save stores the type as sent; RB.5's dry run of a removal: nothing would go
                nameof(IContentService.SaveContentTypeAsync) => site!.Save((SaveContentTypeParameters)args![0]!),
                nameof(IContentService.QueryContentTypesAsync) => site!.Query((QueryContentTypesParameters)args![0]!),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            });
            var provider = AdminRenderer.CreateServices(services =>
            {
                AdminRenderer.AddActionsMenuServices(services);
                services.AddSingleton(content);
                services.AddSingleton<ValidateService<ContentType>>();
                services.AddSingleton<IModalService, ModalService>();
                services.AddSingleton(Fake<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>.Create((_, _) => null));
                services.AddSingleton<IJSRuntime, NoScripts>();
                services.AddSingleton<NavigationManager, EditorAndMediaFixesTests.RecordingNavigationManager>();
                services.AddSingleton<IUnsavedChangesPrompt>(new UnsavedChangesTests.FakePrompt(true, false));
            });
            site = new TypePageSite(provider, types.ToDictionary(t => t.Id, Copy));
            site._page = await site.Renderer.RenderAsync<ContentTypeEditor>(new Dictionary<string, object?>
            {
                [nameof(ContentTypeEditor.ContentTypeId)] = open.Id
            });
            Assert.Empty(site.Renderer.Errors);
            return site;
        }

        private Task<PaginatedList<ContentType>> Query(QueryContentTypesParameters query)
        {
            if (query.UsingCompositionId is { } compositionId)
            {
                _usedByReads[compositionId] = UsedByReads(compositionId) + 1;
            }

            lock (_held)
            {
                if (_held.FirstOrDefault(h => h.When(query)) is { Result: not null } held)
                {
                    _held.Remove(held);
                    return held.Result.Task;
                }
            }

            var types = _types.Values.Select(Copy);
            types = query.UsingCompositionId is { } usedBy ? types.Where(t => t.CompositionIds.Contains(usedBy))
                : query.OnlyCompositions ? types.Where(t => t.IsComposition)
                : types;
            return Task.FromResult(new PaginatedList<ContentType> { Items = types.ToList() });
        }

        private static readonly System.Text.Json.JsonSerializerOptions CopyOptions =
            new() { ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles };

        public static ContentType Copy(ContentType type) => System.Text.Json.JsonSerializer.Deserialize<ContentType>(
            System.Text.Json.JsonSerializer.Serialize(type, CopyOptions), CopyOptions)!;

        public async ValueTask DisposeAsync()
        {
            Assert.Empty(Renderer.Errors);
            await Renderer.DisposeAsync();
            await _provider.DisposeAsync();
        }
    }

    private static readonly ServiceProvider TextServices = AdminRenderer.CreateServices(_ => { });
    private static IStringLocalizer<ZauberText> Text => TextServices.GetRequiredService<IStringLocalizer<ZauberText>>();

    private static IBackOfficeAccessService Access(Func<int, bool> canOpen)
    {
        var count = 0;
        return Fake<IBackOfficeAccessService>.Create((method, args) =>
        {
            Assert.Equal(nameof(IBackOfficeAccessService.CanOpenSectionAsync), method.Name);
            Assert.Equal(Constants.Sections.StructureSection, args![1]);
            return Task.FromResult(canOpen(Interlocked.Increment(ref count)));
        });
    }

    // Allowed when the menu asks, refused when the panel asks at the write
    private static (IBackOfficeAccessService Access, List<int> Asked) AllowedThenRefused()
    {
        var asked = new List<int>();
        var access = Access(count =>
        {
            lock (asked)
            {
                asked.Add(count);
            }

            return count == 1;
        });
        return (access, asked);
    }

    /// <summary>The admin's side panel host, with a content service that records what it is asked.</summary>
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
        public List<string> Calls { get; } = [];

        // A busy button holds both its faces ("Move", "Moving…"): found by the first
        public RenderedElement Button(string text) => Renderer.Elements()
            .Single(e => e.Name == "button" && e.Text.Trim().StartsWith(text, StringComparison.Ordinal) &&
                         !e.Text.Contains("Cancel", StringComparison.Ordinal));

        public static async Task<PanelSite> CreateAsync(IBackOfficeAccessService access)
        {
            PanelSite? site = null;
            var content = Fake<IContentService>.Create((method, args) =>
            {
                lock (site!.Calls)
                {
                    site.Calls.Add(method.Name);
                }

                return method.Name switch
                {
                    nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(new PaginatedList<ContentType>()),
                    nameof(IContentService.GetContentTypeAsync) => Task.FromResult<ContentType?>(null),
                    nameof(IContentService.SaveContentTypeAsync) => Task.FromResult(new HandlerResult<ContentType> { Success = true }),
                    nameof(IContentService.ImportContentTypeAsync) => Task.FromResult(new HandlerResult<ContentType> { Success = true }),
                    _ => throw new InvalidOperationException($"{method.Name} was not expected")
                };
            });
            var provider = AdminRenderer.CreateServices(services =>
            {
                services.AddRadzenComponents();
                services.AddSingleton<NotificationService>();
                services.AddSingleton(access);
                services.AddSingleton(content);
                services.AddSingleton<ValidateService<ContentType>>();
                services.AddSingleton<TreeState>();
                services.AddSingleton<AppState>();
                services.AddAuthorizationCore();
                services.AddSingleton<ZauberCMS.Core.Plugins.ExtensionManager>();
                services.AddSingleton<AuthenticationStateProvider>(new SignedIn());
                services.AddSingleton<IJSRuntime, NoScripts>();
                services.AddSingleton<NavigationManager, LockableNavigationManager>();
                services.AddSingleton<IModalService, ModalService>();
                services.AddSingleton<IUnsavedChangesPrompt>(new UnsavedChangesTests.FakePrompt(true, false));
                services.AddSingleton<IErrorBoundaryLogger, FailingErrorBoundaryLogger>();
            });
            site = new PanelSite(provider);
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

    /// <summary>A file chosen in the browser, its text read from memory.</summary>
    private sealed class TextFile(string name, string text) : IBrowserFile
    {
        private readonly byte[] _bytes = System.Text.Encoding.UTF8.GetBytes(text);
        public string Name => name;
        public DateTimeOffset LastModified => DateTimeOffset.UnixEpoch;
        public long Size => _bytes.Length;
        public string ContentType => "application/json";

        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default) =>
            new MemoryStream(_bytes);
    }

    // A panel's content that throws is caught by the panel's boundary: here, a test failure
    private sealed class FailingErrorBoundaryLogger : IErrorBoundaryLogger
    {
        public ValueTask LogErrorAsync(Exception exception) => throw new InvalidOperationException("The panel failed", exception);
    }

    /// <summary>A user signed in, not an administrator.</summary>
    private sealed class SignedIn : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, "editor"), new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())], "Test"))));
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
}
