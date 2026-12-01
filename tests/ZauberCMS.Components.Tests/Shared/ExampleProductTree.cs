using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using ZauberCMS.Components.Trees;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Shared;

/// <summary>A plugin's own product query, as the example tree in Docs/AdminUI.md "Tree data" uses it.</summary>
public interface IProductTreeService
{
    /// <summary>A page of products in the tree's order, or, with <paramref name="targetId"/>, just that product with
    /// <c>Skip</c> the number before it.</summary>
    Task<ProductPage> GetPageAsync(int skip, int take, Guid? targetId);
}

public sealed record Product(Guid Id, string Name);

public sealed record ProductPage(List<Product> Items, int Skip, int Total);

/// <summary>
/// The plugin tree of Docs/AdminUI.md "Tree data" (ZP-160, Roadmap D340; ZP-180, D410): a level of products a page at
/// a time on <c>BaseTree</c>, following the product page shown, Stay included. Its code is the docs' <c>@code</c>
/// block as written there; its markup is the docs' <c>&lt;BaseTree&gt;</c> as a render tree, because this project does
/// not compile Razor.
/// </summary>
public sealed class ExampleProductTree : ComponentBase, IDisposable
{
    [Inject] public IProductTreeService Products { get; set; } = null!;
    [Inject] public IStringLocalizer<ZauberText> L { get; set; } = null!;
    [Inject] public NavigationManager NavigationManager { get; set; } = null!;
    [Inject] public TreeState TreeState { get; set; } = null!;
    [Inject] public ILogger<ExampleProductTree> Logger { get; set; } = null!;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenComponent<BaseTree<object>>(0);
        builder.AddComponentParameter(1, nameof(BaseTree<object>.Data), _level);
        builder.AddComponentParameter(2, nameof(BaseTree<object>.Value), _value);
        builder.AddComponentParameter(3, nameof(BaseTree<object>.ValueChanged),
            EventCallback.Factory.Create<object>(this, value => _value = value));
        builder.AddComponentParameter(4, nameof(BaseTree<object>.Change), EventCallback.Factory.Create(this, OnChangeAsync));
        builder.AddComponentParameter(5, nameof(BaseTree<object>.HasChildren), (Func<object, bool>)(_ => false));
        builder.AddComponentParameter(6, nameof(BaseTree<object>.ShouldBeExpanded), (Func<object, bool>)(_ => false));
        builder.AddComponentParameter(7, nameof(BaseTree<object>.Template),
            TreeExtensions.CreateStandardTreeTemplate<object>(this, LoadMoreAsync, L));
        builder.AddComponentReferenceCapture(8, tree => _tree = (BaseTree<object>)tree);
        builder.CloseComponent();
    }

    // ---- the docs' @code block ----

    private const string ProductPages = "/admin/products"; // a product's page is /admin/products/{id}

    private BaseTree<object>? _tree;
    private readonly List<object> _level = []; // the level the tree draws, changed in place by TreeLevelPages
    private object? _value;
    private Guid? _shownId; // the product whose page is open
    private Guid? _scrollTo;
    private TreeAddressFollower? _follower;
    private Task _firstPage = Task.CompletedTask;

    protected override async Task OnInitializedAsync()
    {
        // The tree follows the page shown: on every navigation, and after one an editor kept ("Discard unsaved changes?", Keep editing).
        // Made before the first await, so no navigation is missed while the first page loads
        _follower = new TreeAddressFollower(NavigationManager, TreeState, FollowAsync, Logger);
        _firstPage = LoadFirstPageAsync();
        await _firstPage;
    }

    private async Task LoadFirstPageAsync() =>
        _level.AddRange(TreeLevelPages.Rows(await LoadAsync(new TreeLevelRequest(0, TreeLoadMore.PageSize)), parentId: null));

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender && _follower != null)
        {
            await _follower.FollowShownAsync(); // the page open when the tree is first drawn
        }

        if (_scrollTo is { } id && _tree != null)
        {
            _scrollTo = null;
            await _tree.ScrollToItemAsync(id);
        }
    }

    // The product shown is loaded into the level when it is past "Show more", then selected and scrolled to
    private async Task FollowAsync(string path, Func<bool> isCurrent)
    {
        _shownId = TreeAddressFollower.IdAfter(path, ProductPages);
        if (_shownId is not { } id)
        {
            _value = null; // a page with no product: nothing selected
            StateHasChanged();
            return;
        }

        if ((_value as TreeStub)?.Id == id)
        {
            return;
        }

        await _firstPage; // the level's first page is in before the level is brought to the product
        var change = await TreeLevelPages.RevealAsync<TreeStub>(_level, null, id, s => s.Id, LoadAsync, isCurrent);
        if (!isCurrent())
        {
            return; // a navigation since wins
        }

        _value = _level.OfType<TreeStub>().FirstOrDefault(s => s.Id == id);
        _scrollTo = _value != null ? id : null;
        await DrawAsync(change, keepInPlace: null);
    }

    // The keyboard chooses a "Show more" or "Show previous" row by selecting it (Enter): its page is loaded
    private async Task OnChangeAsync()
    {
        if (_value is TreeLoadMore row)
        {
            _value = _level.OfType<TreeStub>().FirstOrDefault(s => s.Id == _shownId);
            await LoadMoreAsync(row);
        }
        else if (_value is TreeStub product && product.Id != _shownId) // the product shown, chosen again: no change
        {
            NavigationManager.NavigateTo(NavigationManager.ToSiteUrl(product.Url!));
        }
    }

    // A row's button, or the row chosen with the keyboard
    private async Task LoadMoreAsync(TreeLoadMore row)
    {
        // After "Show previous" the product that was first stays where it is on the screen
        var first = row.Previous ? _level.OfType<TreeStub>().FirstOrDefault()?.Id : null;
        await DrawAsync(await TreeLevelPages.LoadPageAsync<TreeStub>(_level, row, LoadAsync), first);
    }

    private async Task DrawAsync(TreeLevelChange change, Guid? keepInPlace)
    {
        if (change == TreeLevelChange.Reordered && _tree != null)
        {
            await _tree.RebuildAsync(keepInPlace); // items put before drawn ones: drawn again, in order
        }

        StateHasChanged();
    }

    // The plugin's own query: a page, or where one product is (TargetId: just it, Skip = how many come before it)
    private async Task<TreeLevel<TreeStub>> LoadAsync(TreeLevelRequest request)
    {
        var page = await Products.GetPageAsync(request.Skip, request.Take, request.TargetId);
        return new TreeLevel<TreeStub>
        {
            Items = page.Items.Select(p => new TreeStub
            {
                Id = p.Id, Name = p.Name, Icon = "inventory_2", Url = $"{ProductPages}/{p.Id}"
            }).ToList(),
            Skip = page.Skip,
            TotalItems = page.Total
        };
    }

    public void Dispose() => _follower?.Dispose();
}
