using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Admin;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Models;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The list's own rules on the block rows (the P4 merge of lane p4a's R4.7 and R4.10 with lane p4b's R4.1 and R4.13;
/// mock-ups blocklist/bl-00b, bl-01, bl-03): the count sits in the bar beside Expand all; at the list's maximum Add and
/// the insert points are left out and a line says why, in the place the nesting limit's line takes; the minimum is
/// beside Add, whose text is the list's own label; a block of a type the list no longer allows says "Not allowed" on
/// its row and why under the list; the blocks inside an open block are read in both value formats, never listing a
/// settings row as a block.
/// </summary>
public class BlockListRulesTests
{
    private const string ListName = "Page sections";

    private static IRenderedComponent<CascadingValue<ContentEditScope>> RenderList(AdminTestContext context,
        BlockListEditorSettingsModel settings, Content[] blocks, int depth = 0, bool readOnly = false)
    {
        var scope = ContentEditScope.CreateRoot();
        for (var i = 0; i < depth; i++)
        {
            scope = scope.BeginChild();
        }

        // In the property row as the content editor shows it: DynamicContentProperty, which names the list
        return context.Render<CascadingValue<ContentEditScope>>(p => p
            .Add(x => x.Value, scope)
            .AddChildContent<DynamicContentProperty>(row => row
                .Add(x => x.ComponentType, typeof(BlockListEditorProperty))
                .Add(x => x.PropertyName, ListName)
                .Add(x => x.PropertyAlias, "sections")
                .Add(x => x.Value, JsonSerializer.Serialize(blocks.Select(b => b.Id)))
                .Add(x => x.Settings, JsonSerializer.Serialize(settings))
                .Add(x => x.ReadOnly, readOnly)));
    }

    private static Content Faq(string question) =>
        BlockListKeyboardTests.Block(BlockListKeyboardTests.FaqTypeId, "Block", question);

    private static Content Plain(string name) => BlockListKeyboardTests.Block(BlockListKeyboardTests.PlainTypeId, name, null);

    [Fact]
    public void Count_sits_in_the_bar_before_the_toggle()
    {
        using var context = new AdminTestContext();
        Content[] blocks = [Faq("Parking?"), Faq("Opening hours?")];
        BlockListKeyboardTests.AddListServices(context.Services, blocks);

        var withMax = RenderList(context, new BlockListEditorSettingsModel { MaxBlocks = 3 }, blocks);
        withMax.WaitForAssertion(() => Assert.Equal(2, withMax.FindAll(".block-list-item").Count));
        var bar = withMax.Find(".block-list-bar");
        Assert.Equal(["block-list-count", "block-list-bulk"],
            bar.Children.Select(c => c.ClassList.Contains("block-list-count") ? "block-list-count"
                : c.ClassList.Contains("block-list-bulk") ? "block-list-bulk" : c.ClassName ?? string.Empty));
        Assert.Equal("2 of 3 blocks", bar.QuerySelector(".block-list-count")!.TextContent);
        Assert.Equal("2", bar.QuerySelector(".block-list-count b")!.TextContent);

        var noMax = RenderList(context, new BlockListEditorSettingsModel(), blocks);
        noMax.WaitForAssertion(() => Assert.Equal(2, noMax.FindAll(".block-list-item").Count));
        Assert.Equal("2 blocks", noMax.Find(".block-list-bar .block-list-count").TextContent);
        Assert.Empty(noMax.FindAll(".block-list-count b"));
    }

    [Fact]
    public void At_the_maximum_add_and_insert_points_are_left_out_and_the_line_says_why()
    {
        using var context = new AdminTestContext();
        Content[] blocks = [Faq("Parking?"), Faq("Opening hours?")];
        BlockListKeyboardTests.AddListServices(context.Services, blocks);

        var full = RenderList(context, new BlockListEditorSettingsModel { MaxBlocks = 2 }, blocks);
        full.WaitForAssertion(() => Assert.Equal(2, full.FindAll(".block-list-item").Count));
        Assert.Empty(full.FindAll(".block-list-add"));
        Assert.Empty(full.FindAll("button.block-drop-zone"));
        var max = full.Find(".block-list-max");
        Assert.Equal("status", max.GetAttribute("role"));
        Assert.Equal("Maximum of 2 blocks reached", max.QuerySelector("span")!.TextContent.Trim());
        Assert.Empty(full.FindAll(".block-list-limit"));
        // The blocks still open, move and delete
        Assert.Single(full.FindAll("button[aria-label='Edit Q: Parking?']"));

        // Under it: Add, the insert points and the minimum beside Add
        var room = RenderList(context, new BlockListEditorSettingsModel { MinBlocks = 3, MaxBlocks = 4 }, blocks);
        room.WaitForAssertion(() => Assert.Equal(2, room.FindAll(".block-list-item").Count));
        Assert.Equal(2, room.FindAll("button.block-drop-zone").Count);
        Assert.Equal("At least 3", room.Find(".block-list-add .block-list-min").TextContent);
        Assert.Empty(room.FindAll(".block-list-max"));

        // At the nesting limit too, its own line is the one said
        var deep = RenderList(context, new BlockListEditorSettingsModel { MaxBlocks = 2 }, blocks, BlockLimits.MaxDepth);
        deep.WaitForAssertion(() => Assert.Equal(2, deep.FindAll(".block-list-item").Count));
        Assert.Single(deep.FindAll(".block-list-limit"));
        Assert.Empty(deep.FindAll(".block-list-max"));
        Assert.Empty(deep.FindAll(".block-list-add"));
    }

    [Fact]
    public void Add_reads_the_lists_label()
    {
        using var context = new AdminTestContext();
        BlockListKeyboardTests.AddListServices(context.Services, []);
        string AddText(BlockListEditorSettingsModel settings)
        {
            var list = RenderList(context, settings, []);
            return list.Find(".block-list-add .rz-button-text").TextContent.Trim();
        }

        Assert.Equal("Add section", AddText(new BlockListEditorSettingsModel { CreateLabel = "Add section" }));
        Assert.Equal("Add FAQ item", AddText(new BlockListEditorSettingsModel
        {
            Blocks = [new BlockListBlockType { ElementTypeId = BlockListKeyboardTests.FaqTypeId }]
        }));
        Assert.Equal("Add block", AddText(new BlockListEditorSettingsModel
        {
            Blocks =
            [
                new BlockListBlockType { ElementTypeId = BlockListKeyboardTests.FaqTypeId },
                new BlockListBlockType { ElementTypeId = BlockListKeyboardTests.PlainTypeId }
            ]
        }));
        Assert.Equal("Add block", AddText(new BlockListEditorSettingsModel()));
    }

    [Fact]
    public void A_block_of_a_type_the_list_no_longer_allows_says_so()
    {
        using var context = new AdminTestContext();
        var parking = Faq("Parking?");
        var hours = Faq("Opening hours?");
        var text = Plain("Intro");
        Content[] blocks = [parking, text, hours];
        BlockListKeyboardTests.AddListServices(context.Services, blocks);

        var list = RenderList(context, new BlockListEditorSettingsModel
        {
            Blocks = [new BlockListBlockType { ElementTypeId = BlockListKeyboardTests.PlainTypeId }]
        }, blocks);
        list.WaitForAssertion(() => Assert.Equal(3, list.FindAll(".block-list-item").Count));

        var rows = list.FindAll(".block-list-item");
        Assert.Equal([true, false, true], rows.Select(r => r.ClassList.Contains("is-error")));
        var badge = rows[0].QuerySelector(".block-list-item-error")!;
        Assert.Equal("Not allowed", badge.QuerySelector("span")!.TextContent.Trim());
        Assert.Null(rows[1].QuerySelector(".block-list-item-error"));
        // Edit says it too
        Assert.Contains(badge.Id!, list.Find("button[aria-label='Edit Q: Parking?']").GetAttribute("aria-describedby"));

        // Why, under the list: once for the type, named by the list's row
        var reason = Assert.Single(list.FindAll(".block-list-error"));
        Assert.Equal("FAQ item isn't allowed in Page sections. Delete this block before you change the list.",
            reason.QuerySelector("span")!.TextContent.Trim());

        // Read-only (a page in the recycle bin): the row's badge, but not the line that asks for a delete
        var readOnly = RenderList(context, new BlockListEditorSettingsModel
        {
            Blocks = [new BlockListBlockType { ElementTypeId = BlockListKeyboardTests.PlainTypeId }]
        }, blocks, readOnly: true);
        readOnly.WaitForAssertion(() => Assert.Equal(3, readOnly.FindAll(".block-list-item").Count));
        Assert.Equal(2, readOnly.FindAll(".block-list-item-error").Count);
        Assert.Empty(readOnly.FindAll(".block-list-error"));

        // No types named: every type is allowed
        var open = RenderList(context, new BlockListEditorSettingsModel(), blocks);
        open.WaitForAssertion(() => Assert.Equal(3, open.FindAll(".block-list-item").Count));
        Assert.Empty(open.FindAll(".block-list-item.is-error"));
        Assert.Empty(open.FindAll(".block-list-error"));
    }

    [Fact]
    public void Nested_rows_read_pairs_and_leave_out_settings_rows()
    {
        var child = Faq("Inside?");
        var other = Faq("Also inside?");
        var settings = Plain("Hero settings");
        var pairs = $$"""[{"contentId":"{{child.Id}}","settingsId":"{{settings.Id}}"},"{{other.Id}}"]""";

        // The one reader: the blocks of either format, in order, never the settings rows
        Assert.Equal([child.Id, other.Id], BlockListEditorProperty.ReadBlockIds(pairs));
        Assert.Equal([child.Id], BlockListEditorProperty.ReadBlockIds($"[\"{child.Id}\"]"));
        Assert.Null(BlockListEditorProperty.ReadBlockIds("not a list"));

        var container = Plain("Container");
        container.PropertyData = [new ContentPropertyValue { Alias = "items", ContentTypePropertyId = Guid.NewGuid(), Value = pairs }];
        using var context = new AdminTestContext();
        BlockListKeyboardTests.AddListServices(context.Services, [container, child, other, settings]);

        var list = RenderList(context, new BlockListEditorSettingsModel(), [container]);
        list.WaitForAssertion(() => Assert.Single(list.FindAll(".block-list-item")));
        list.Find(".block-list-item-toggle").Click();

        list.WaitForAssertion(() => Assert.Equal(2, list.FindAll(".block-list-child").Count));
        Assert.Equal(["Q: Inside?", "Q: Also inside?"],
            list.FindAll(".block-list-child-name").Select(n => n.TextContent));
        Assert.DoesNotContain("Hero settings", list.Find(".block-list-children").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Loads_element_types_with_int_max_value_page_size()
    {
        using var context = new AdminTestContext();
        int? requestedPageSize = null;
        context.Services.AddScoped<ZauberCMS.Core.Plugins.ExtensionManager>();
        context.Services.AddScoped<ZauberCMS.Core.Content.Interfaces.IBlockLabelService, ZauberCMS.Core.Content.Services.BlockLabelService>();
        context.Services.AddSingleton(Fake<ZauberCMS.Core.Shared.Services.ICacheService>.Create((_, args) =>
            ((Delegate)args![1]!).DynamicInvoke()));
        context.Services.AddSingleton(Fake<ZauberCMS.Core.Content.Interfaces.IContentService>.Create((method, args) => method.Name switch
        {
            nameof(ZauberCMS.Core.Content.Interfaces.IContentService.QueryContentTypesAsync) => RecordTypes((ZauberCMS.Core.Content.Parameters.QueryContentTypesParameters)args![0]!),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        Task<ZauberCMS.Core.Shared.Models.PaginatedList<ContentType>> RecordTypes(ZauberCMS.Core.Content.Parameters.QueryContentTypesParameters p)
        {
            requestedPageSize = p.AmountPerPage;
            return Task.FromResult(new ZauberCMS.Core.Shared.Models.PaginatedList<ContentType> { Items = [] });
        }

        RenderList(context, new BlockListEditorSettingsModel(), []);
        Assert.Equal(int.MaxValue, requestedPageSize);
    }

    [Fact]
    public void Empty_list_shows_empty_box_without_count_bar_and_read_only_shows_quiet_text()
    {
        using var context = new AdminTestContext();
        BlockListKeyboardTests.AddListServices(context.Services, []);

        // Editable empty list with MaxBlocks: no floating "0 of 8 blocks" bar, dashed empty box with view_agenda & outlined Add
        var plain = RenderList(context, new BlockListEditorSettingsModel { MaxBlocks = 8 }, []);
        Assert.Empty(plain.FindAll(".block-list-bar"));
        var empty = plain.Find(".block-list-empty");
        Assert.Equal("view_agenda", empty.QuerySelector(".block-list-empty-icon .rzi")!.TextContent.Trim());
        Assert.Equal("No blocks yet", empty.QuerySelector(".block-list-empty-title")!.TextContent.Trim());
        Assert.Empty(empty.QuerySelectorAll(".block-list-empty-text"));
        var addButton = empty.QuerySelector(".block-list-add .rz-button")!;
        Assert.Contains("rz-variant-outlined", addButton.ClassName);
        Assert.Equal("Add block", addButton.QuerySelector(".rz-button-text")!.TextContent.Trim());

        // Editable empty list with MinBlocks = 1 and MinBlocks = 2: singular/plural minimum help line
        var min1 = RenderList(context, new BlockListEditorSettingsModel { MinBlocks = 1 }, []);
        Assert.Equal("Add at least 1 block.", min1.Find(".block-list-empty .block-list-empty-text").TextContent.Trim());
        var min2 = RenderList(context, new BlockListEditorSettingsModel { MinBlocks = 2 }, []);
        Assert.Equal("Add at least 2 blocks.", min2.Find(".block-list-empty .block-list-empty-text").TextContent.Trim());

        // Editable empty list at depth 20: depth limit message replaces empty box & Add
        var deep = RenderList(context, new BlockListEditorSettingsModel { MinBlocks = 1 }, [], depth: BlockLimits.MaxDepth);
        Assert.Empty(deep.FindAll(".block-list-empty"));
        Assert.Empty(deep.FindAll(".block-list-add"));
        Assert.Single(deep.FindAll(".block-list-limit"));

        // Read-only empty list (recycle bin): quiet .zauber-ro text, no blank void, no count bar
        var ro = RenderList(context, new BlockListEditorSettingsModel(), [], readOnly: true);
        Assert.Empty(ro.FindAll(".block-list-bar"));
        Assert.Empty(ro.FindAll(".block-list-empty"));
        Assert.Empty(ro.FindAll(".block-list-add"));
        Assert.Equal("No blocks yet", ro.Find(".zauber-ro").TextContent.Trim());

        // Read-only empty list with a compatible clipboard entry also shows Paste inside the empty box when editable
        using var clipContext = new AdminTestContext();
        BlockListKeyboardTests.AddListServices(clipContext.Services, []);
        var copy = new BlockClipboardEntry
        {
            BlockId = Guid.NewGuid(),
            ContentTypeId = BlockListKeyboardTests.FaqTypeId,
            Label = "Copied FAQ",
            Blocks = [new BlockClipboardBlock { Id = Guid.NewGuid(), ContentTypeId = BlockListKeyboardTests.FaqTypeId }]
        };
        clipContext.Services.AddSingleton(Fake<ZauberCMS.Core.Content.Interfaces.IBlockClipboardStore>.Create((m, _) =>
            m.Name == nameof(ZauberCMS.Core.Content.Interfaces.IBlockClipboardStore.GetEntriesAsync)
                ? Task.FromResult<IReadOnlyList<BlockClipboardEntry>>([copy]) : null));
        clipContext.Services.AddSingleton(Fake<ZauberCMS.Core.Content.Interfaces.IBlockClipboardService>.Create((_, _) => null));

        var withPaste = RenderList(clipContext, new BlockListEditorSettingsModel(), []);
        withPaste.WaitForAssertion(() =>
        {
            var buttons = withPaste.FindAll(".block-list-empty .block-list-add .rz-button-text")
                .Select(b => b.TextContent.Trim()).ToList();
            Assert.Equal(["Add block", "Paste"], buttons);
        });
    }
}
