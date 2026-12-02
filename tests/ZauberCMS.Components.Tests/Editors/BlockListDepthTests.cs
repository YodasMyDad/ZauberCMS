using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Models;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The nesting limit in the list (UI redesign R4.13; guide §8.8; mock-up blocklist/bl-00b "Depth limit"): a block at
/// level <see cref="BlockLimits.MaxDepth"/> (20) holds no blocks, so a list in its panel leaves out Add block and the
/// insert points and says why in their place; its blocks (from older data) still open, move and delete. The level comes
/// from the edit scope (<see cref="ContentEditScope.Depth"/>: 0 for the page's editor, one more for each block panel).
/// </summary>
public class BlockListDepthTests
{
    private static ContentEditScope ScopeAt(int depth)
    {
        var scope = ContentEditScope.CreateRoot();
        for (var i = 0; i < depth; i++)
        {
            scope = scope.BeginChild();
        }

        return scope;
    }

    private static IRenderedComponent<CascadingValue<ContentEditScope>> ListAt(AdminTestContext context, int depth,
        params Content[] blocks) =>
        context.Render<CascadingValue<ContentEditScope>>(p => p
            .Add(x => x.Value, ScopeAt(depth))
            .AddChildContent<BlockListEditorProperty>(list => list
                .Add(x => x.Value, JsonSerializer.Serialize(blocks.Select(b => b.Id)))
                .Add(x => x.Settings, "{}")));

    [Fact]
    public void Add_left_out_at_level_20()
    {
        Assert.Equal(0, ContentEditScope.CreateRoot().Depth);
        Assert.Equal(1, ContentEditScope.CreateRoot().BeginChild().Depth);
        Assert.Equal(20, ScopeAt(20).Depth);

        using var context = new AdminTestContext();
        var block = BlockListKeyboardTests.Block(BlockListKeyboardTests.FaqTypeId, "Deep", "Too deep?");
        BlockListKeyboardTests.AddListServices(context.Services, [block]);

        // In a block at level 19 the list adds blocks at level 20: Add and the insert points are there
        var level19 = ListAt(context, 19, block);
        level19.WaitForAssertion(() => Assert.Single(level19.FindAll(".block-list-item")));
        Assert.Single(level19.FindAll(".block-list-add button"));
        Assert.Single(level19.FindAll("button.block-drop-zone"));
        Assert.Empty(level19.FindAll(".block-list-limit"));

        // In a block at level 20: no Add, no insert point, and the reason in their place
        var level20 = ListAt(context, BlockLimits.MaxDepth, block);
        level20.WaitForAssertion(() => Assert.Single(level20.FindAll(".block-list-item")));
        Assert.Empty(level20.FindAll(".block-list-add"));
        Assert.Empty(level20.FindAll("button.block-drop-zone"));
        var limit = level20.Find(".block-list-limit");
        Assert.Equal("status", limit.GetAttribute("role"));
        Assert.Equal("Blocks can't be nested deeper than 20 levels.", limit.QuerySelector("span")!.TextContent.Trim());
        // Its blocks still open, move and delete
        Assert.Single(level20.FindAll("button[aria-label='Edit Q: Too deep?']"));
        Assert.Single(level20.FindAll("button[aria-label='Actions for Q: Too deep?']"));

        // An empty list at the limit says it too
        var empty = ListAt(context, BlockLimits.MaxDepth);
        Assert.Empty(empty.FindAll(".block-list-add"));
        Assert.Single(empty.FindAll(".block-list-limit"));
    }
}
