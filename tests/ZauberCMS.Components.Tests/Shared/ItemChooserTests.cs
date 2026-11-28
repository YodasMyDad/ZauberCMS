using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using ZauberCMS.Components.Shared;

namespace ZauberCMS.Components.Tests.Shared;

/// <summary>
/// ZA-316: the Add Property and element-type choosers added the first match as soon as a letter was typed in their
/// search box (Radzen's list box chose on its type-ahead). Typing only filters now; a click (or Enter or Space on
/// the item's button) chooses.
/// </summary>
public class ItemChooserTests
{
    private sealed record Item(string Name, string? Description = null);

    private static readonly Item[] Editors =
    [
        new("Navigation Tree", "Links in a tree"),
        new("Numeric", "A number"),
        new("Text Box")
    ];

    [Fact]
    public async Task ZA316_a_typed_letter_filters_the_list_and_chooses_nothing()
    {
        var chosen = new List<Item>();
        await using var site = await RenderAsync(chosen);

        var search = site.Renderer.Elements().Single(e => e.Name == "input");
        Assert.Equal("search", search["type"]);
        await site.Renderer.RaiseAsync(search, "oninput", new ChangeEventArgs { Value = "N" });

        Assert.Empty(chosen);
        Assert.Equal(["Navigation Tree", "Numeric"], ItemNames(site.Renderer));

        await site.Renderer.RaiseAsync(search, "oninput", new ChangeEventArgs { Value = "Numeric" });
        Assert.Empty(chosen);
        Assert.Equal(["Numeric"], ItemNames(site.Renderer));
        Assert.Empty(site.Renderer.Errors);
    }

    [Fact]
    public async Task ZA316_a_click_on_an_item_chooses_it()
    {
        var chosen = new List<Item>();
        await using var site = await RenderAsync(chosen);

        var numeric = ItemButtons(site.Renderer).Single(e => e.Text.StartsWith("Numeric", StringComparison.Ordinal));
        await site.Renderer.RaiseAsync(numeric, "onclick", new MouseEventArgs());

        Assert.Equal([Editors[1]], chosen);
    }

    [Fact]
    public async Task ZA316_items_are_buttons_described_by_their_description_and_the_search_is_named()
    {
        await using var site = await RenderAsync([]);
        var elements = site.Renderer.Elements();

        Assert.DoesNotContain(elements, e => e["role"] == "listbox");
        Assert.Equal("Search property editors", elements.Single(e => e.Name == "input")["aria-label"]);
        var buttons = ItemButtons(site.Renderer);
        Assert.Equal(3, buttons.Count);
        Assert.All(buttons, b => Assert.Equal("button", b["type"]));
        var description = elements.Single(e => e.Text == "Links in a tree");
        Assert.Equal(description["id"], buttons[0]["aria-describedby"]);
        Assert.Null(buttons[2]["aria-describedby"]); // no description, nothing to point at
    }

    [Fact]
    public void ZA316_the_search_matches_anywhere_in_the_name_ignoring_case_and_spaces_round_it()
    {
        Assert.Equal(["Navigation Tree"], ItemChooser<Item>.Filter(Editors, i => i.Name, " tree ").Select(i => i.Name));
        Assert.Equal(3, ItemChooser<Item>.Filter(Editors, i => i.Name, "").Count);
        Assert.Empty(ItemChooser<Item>.Filter(Editors, i => i.Name, "colour"));
    }

    [Fact]
    public async Task ZA316_nothing_matching_is_said()
    {
        await using var site = await RenderAsync([]);
        var search = site.Renderer.Elements().Single(e => e.Name == "input");

        await site.Renderer.RaiseAsync(search, "oninput", new ChangeEventArgs { Value = "colour" });

        Assert.Empty(ItemButtons(site.Renderer));
        Assert.Contains(site.Renderer.Elements(), e => e["role"] == "status" && e.Text == "Nothing matches the search.");
    }

    private static List<RenderedElement> ItemButtons(InteractiveRenderer renderer) =>
        renderer.Elements().Where(e => e.Name == "button" && e.Handlers.ContainsKey("onclick")).ToList();

    private static List<string> ItemNames(InteractiveRenderer renderer) =>
        renderer.Elements().Where(e => e["class"] == "zauber-item-chooser-name").Select(e => e.Text).ToList();

    private static async Task<RenderedSite> RenderAsync(List<Item> chosen)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IJSRuntime, NoJs>();
        services.AddSingleton<NavigationManager, LockableNavigationManager>();
        AdminRenderer.AddImportedServices(services);
        var provider = services.BuildServiceProvider();
        var renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        await renderer.RenderAsync<ItemChooser<Item>>(new Dictionary<string, object?>
        {
            [nameof(ItemChooser<Item>.Items)] = Editors,
            [nameof(ItemChooser<Item>.Text)] = (Func<Item, string?>)(i => i.Name),
            [nameof(ItemChooser<Item>.Description)] = (Func<Item, string?>)(i => i.Description),
            [nameof(ItemChooser<Item>.SearchLabel)] = "Search property editors",
            [nameof(ItemChooser<Item>.OnChoose)] = new EventCallback<Item>(null, (Action<Item>)chosen.Add)
        });
        return new RenderedSite(provider, renderer);
    }

    private sealed class RenderedSite(ServiceProvider provider, InteractiveRenderer renderer) : IAsyncDisposable
    {
        public InteractiveRenderer Renderer { get; } = renderer;

        public async ValueTask DisposeAsync()
        {
            await Renderer.DisposeAsync();
            await provider.DisposeAsync();
        }
    }

    private sealed class NoJs : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => default;
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => default;
    }
}
