using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.Localization;
using ZauberCMS.Components.Trees;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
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
/// The plugin tree of Docs/AdminUI.md "Tree data" (ZP-160, Roadmap D340): a level of products a page at a time on
/// <c>BaseTree</c>, following the product shown. Its code is the docs' <c>@code</c> block as written there; its
/// markup is the docs' <c>&lt;BaseTree&gt;</c> as a render tree, because this project does not compile Razor.
/// </summary>
public sealed class ExampleProductTree : ComponentBase
{
    [Inject] public IProductTreeService Products { get; set; } = null!;
    [Inject] public IStringLocalizer<ZauberText> L { get; set; } = null!;
    [Inject] public NavigationManager NavigationManager { get; set; } = null!;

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

    /// <summary>The product whose page is open (a section tree reads it from the address on every navigation).</summary>
    [Parameter] public Guid? ShownId { get; set; }

    private BaseTree<object>? _tree;
    private readonly List<object> _level = []; // the level the tree draws, changed in place by TreeLevelPages
    private object? _value;
    private Guid? _scrollTo;

    protected override async Task OnInitializedAsync()
    {
        var first = TreeLevelPages.Rows(await LoadAsync(new TreeLevelRequest(0, TreeLoadMore.PageSize)), parentId: null);
        if (_level.Count == 0) // a product shown meanwhile may have loaded the level already
        {
            _level.AddRange(first);
        }
    }

    // The product shown is loaded into the level when it is past "Show more", then selected and scrolled to
    protected override async Task OnParametersSetAsync()
    {
        if (ShownId is not { } id)
        {
            _value = null; // a page with no product: nothing selected
            return;
        }

        if ((_value as TreeStub)?.Id == id)
        {
            return;
        }

        var change = await TreeLevelPages.RevealAsync<TreeStub>(_level, null, id, s => s.Id, LoadAsync,
            isCurrent: () => ShownId == id);
        if (ShownId != id)
        {
            return; // a navigation since wins
        }

        await DrawAsync(change, keepInPlace: null);
        _value = _level.OfType<TreeStub>().FirstOrDefault(s => s.Id == id);
        _scrollTo = _value != null ? id : null;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_scrollTo is { } id && _tree != null)
        {
            _scrollTo = null;
            await _tree.ScrollToItemAsync(id);
        }
    }

    // The keyboard chooses a "Show more" or "Show previous" row by selecting it (Enter): its page is loaded
    private async Task OnChangeAsync()
    {
        if (_value is TreeLoadMore row)
        {
            _value = _level.OfType<TreeStub>().FirstOrDefault(s => s.Id == ShownId);
            await LoadMoreAsync(row);
        }
        else if (_value is TreeStub product)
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
                Id = p.Id, Name = p.Name, Icon = "inventory_2", Url = $"/admin/products/{p.Id}"
            }).ToList(),
            Skip = page.Skip,
            TotalItems = page.Total
        };
    }
}
