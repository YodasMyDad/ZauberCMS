using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Components.Editors.ToolbarItems;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.RTE.Models;
using ZauberCMS.RTE.Services;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// ZA-654 (R3.18): the ZauberCMS editor's block format button shows the block the cursor is in ("Paragraph", "H2") but
/// ZauberCMS.RTE names it "Headings", so its visible text was not part of its name (axe label-content-name-mismatch,
/// WCAG 2.5.3, on every screen with the editor). ZauberCMS's own item takes the package's place by its id and is named
/// by what the button shows first. The E2E <c>RichTextTests.ZA654_…</c> runs axe on the editor itself.
/// </summary>
public class HeadingsToolbarItemTests
{
    [Theory]
    [InlineData("p", "Paragraph, headings")]
    [InlineData("h2", "H2, headings")]
    [InlineData("h6", "H6, headings")]
    [InlineData("pre", "Code block, headings")]
    [InlineData("li", "Headings")]
    [InlineData("", "Headings")]
    public async Task ZA654_the_button_is_named_by_the_block_it_shows_first(string block, string name)
    {
        await using var services = Services();
        var item = new HeadingsToolbarItem(services.GetRequiredService<IToolbarItemCatalog>(), EditorText.English);

        // The toolbar asks the item for its state before the button is drawn, as the package's toolbar does
        var state = EditorState.Empty with { BlockType = block };
        item.IsEnabled(state);
        item.IsActive(state);

        Assert.Equal(name, item.Label);
        Assert.Equal("Paragraph, headings and code block", item.Tooltip);
    }

    [Fact]
    public async Task Before_the_editor_has_a_state_it_is_named_Headings()
    {
        await using var services = Services();
        var item = new HeadingsToolbarItem(services.GetRequiredService<IToolbarItemCatalog>(), EditorText.English);
        Assert.Equal("Headings", item.Label);
    }

    [Fact]
    public async Task ZA654_the_editor_takes_ZauberCMS_s_block_format_menu_in_place_of_the_package_s()
    {
        await using var services = Services();
        var headings = services.GetRequiredService<IToolbarItemCatalog>().GetItems().Single(d => d.Id == ToolbarItemIds.Headings);

        Assert.False(headings.IsBuiltIn);
        Assert.Equal(ToolbarItemKind.Dropdown, headings.Kind);
        Assert.Equal([ToolbarItemIds.Paragraph, ToolbarItemIds.Heading1, ToolbarItemIds.Heading2, ToolbarItemIds.Heading3,
            ToolbarItemIds.Heading4, ToolbarItemIds.Heading5, ToolbarItemIds.Heading6, ToolbarItemIds.CodeBlock], headings.ChildItemIds);
    }

    [Fact]
    public async Task The_block_shown_is_named_by_the_editor_s_own_item_for_it()
    {
        // A site that replaces a heading's item (a later item with the same id wins) has its label in the name
        await using var services = Services(o => o.AddToolbarItem(new RenamedHeading()));
        var item = new HeadingsToolbarItem(services.GetRequiredService<IToolbarItemCatalog>(), EditorText.English);
        var state = EditorState.Empty with { BlockType = "h2" };
        item.IsActive(state);

        Assert.Equal("Subheading, headings", item.Label);
    }

    // The editor's items as ZauberSetup registers them: the package's, then every item in ZauberCMS.Components
    private static ServiceProvider Services(Action<ZauberRteOptions>? more = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Fake<Blazored.Modal.Services.IModalService>.Create((method, _) =>
            throw new InvalidOperationException($"{method.Name} was not expected")));
        services.AddSingleton(EditorText.English);
        services.AddZauberRte(o =>
        {
            o.AddToolbarItemsFromAssembly(typeof(HeadingsToolbarItem).Assembly);
            more?.Invoke(o);
        });
        return services.BuildServiceProvider();
    }

    private sealed class RenamedHeading : ToolbarItemBase
    {
        public override string Id => ToolbarItemIds.Heading2;
        public override string Label => "Subheading";
        public override bool IsActive(EditorState state) => state.BlockType == "h2";
        public override Task ExecuteAsync(IEditorApi api, CancellationToken cancellationToken) =>
            api.SetBlockTypeAsync("h2", cancellationToken: cancellationToken);
    }
}
