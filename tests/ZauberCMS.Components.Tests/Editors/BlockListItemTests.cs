using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Components;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Models;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// A block's row (UI redesign R4.1; guide §8.1; mock-ups blocklist/bl-00b, bl-01; RV-35): the Settings action (the row's
/// button and its ⋮ item) shows only for a block whose type has a settings element type in the list, and only when the
/// list can open the block's settings; otherwise it is left out, never shown disabled (guide §2.1).
/// </summary>
public class BlockListItemTests
{
    private static IRenderedComponent<BlockListItem> Row(AdminTestContext context, bool showSettings, bool canOpenSettings) =>
        context.Render<BlockListItem>(p =>
        {
            p.Add(x => x.Content, BlockListKeyboardTests.Block(BlockListKeyboardTests.FaqTypeId, "The studio", null))
                .Add(x => x.ContentType, BlockListKeyboardTests.FaqType)
                .Add(x => x.Index, 0)
                .Add(x => x.Count, 1)
                .Add(x => x.ShowSettings, showSettings)
                .Add(x => x.OnEdit, _ => { })
                .Add(x => x.OnDelete, _ => { });
            if (canOpenSettings)
            {
                p.Add(x => x.OnSettings, _ => { });
            }
        });

    [Fact]
    public void Settings_action_only_for_types_with_settings()
    {
        using var context = new AdminTestContext();

        // A type with a settings element type: the tune button "Settings for …" and a Settings item after Edit
        var with = Row(context, showSettings: true, canOpenSettings: true);
        var button = with.Find("button[aria-label='Settings for The studio']");
        Assert.Equal("Settings", button.GetAttribute("title"));
        Assert.Equal(["Edit", "Settings", "Delete…"], with.Instance.MenuItems().Select(i => i.Text));

        // A type without one: neither
        var without = Row(context, showSettings: false, canOpenSettings: true);
        Assert.Empty(without.FindAll("button[aria-label='Settings for The studio']"));
        Assert.DoesNotContain("Settings", without.Instance.MenuItems().Select(i => i.Text));

        // A list that cannot open settings (no settings view yet): left out too, never a dead button
        var cannot = Row(context, showSettings: true, canOpenSettings: false);
        Assert.Empty(cannot.FindAll("button[aria-label='Settings for The studio']"));
        Assert.DoesNotContain("Settings", cannot.Instance.MenuItems().Select(i => i.Text));
    }

    [Fact]
    public void A_read_only_row_opens_to_read_with_no_handle_menu_or_toggle()
    {
        using var context = new AdminTestContext();
        context.Services.AddScoped<ZauberCMS.Core.Plugins.ExtensionManager>();
        var row = context.Render<BlockListItem>(p => p
            .Add(x => x.Content, BlockListKeyboardTests.Block(BlockListKeyboardTests.FaqTypeId, "The studio", null))
            .Add(x => x.ContentType, BlockListKeyboardTests.FaqType)
            .Add(x => x.Index, 0)
            .Add(x => x.Count, 1)
            .Add(x => x.Expanded, true)
            .Add(x => x.ReadOnly, true)
            .Add(x => x.OnEdit, _ => { }));

        // Open is a link (a disabled fieldset leaves it usable, D462) with its word, and the preview shows
        var open = row.Find("a.block-list-item-open");
        Assert.Equal("Open The studio", open.GetAttribute("aria-label"));
        Assert.Contains("Open", open.TextContent);
        Assert.Empty(row.FindAll(".block-list-item-handle"));
        Assert.Empty(row.FindAll(".block-list-item-toggle"));
        Assert.Empty(row.FindAll("[aria-haspopup=menu]"));
        Assert.Single(row.FindAll(".block-list-item-preview"));
        Assert.Equal("false", row.Find(".block-list-item").GetAttribute("draggable"));
    }

    [Fact]
    public void Copy_to_clipboard_in_the_menu_only_when_the_list_copies()
    {
        using var context = new AdminTestContext();

        // The list copies (R4.9, bl-01x): after Edit and Settings, before the moves and Delete
        var copies = context.Render<BlockListItem>(p => p
            .Add(x => x.Content, BlockListKeyboardTests.Block(BlockListKeyboardTests.FaqTypeId, "The studio", null))
            .Add(x => x.ContentType, BlockListKeyboardTests.FaqType)
            .Add(x => x.Index, 0)
            .Add(x => x.Count, 2)
            .Add(x => x.ShowSettings, true)
            .Add(x => x.OnEdit, _ => { })
            .Add(x => x.OnSettings, _ => { })
            .Add(x => x.OnCopy, _ => { })
            .Add(x => x.OnMoveDown, _ => { })
            .Add(x => x.OnDelete, _ => { }));
        Assert.Equal(["Edit", "Settings", "Copy to clipboard", "Move down", "Delete…"],
            copies.Instance.MenuItems().Select(i => i.Text));

        // A list with no clipboard (or read-only): no Copy, never a dead item
        var without = Row(context, showSettings: false, canOpenSettings: false);
        Assert.DoesNotContain("Copy to clipboard", without.Instance.MenuItems().Select(i => i.Text));
    }

    [Fact]
    public void Drop_without_dragend_clears_is_dragsource_and_js_sets_dataTransfer_for_firefox()
    {
        using var context = new AdminTestContext();
        var a = BlockListKeyboardTests.Block(BlockListKeyboardTests.FaqTypeId, "A", "Alpha?");
        var b = BlockListKeyboardTests.Block(BlockListKeyboardTests.FaqTypeId, "B", "Bravo?");
        BlockListKeyboardTests.AddListServices(context.Services, [a, b]);
        var value = JsonSerializer.Serialize(new[] { a.Id, b.Id });

        var list = context.Render<BlockListEditorProperty>(p => p
            .Add(x => x.Value, value)
            .Add(x => x.Settings, "{}")
            .Add(x => x.ValueChanged, v => value = v));
        list.WaitForAssertion(() => Assert.Equal(2, list.FindAll(".block-list-item").Count));

        // Start dragging Alpha, drag over Bravo, then drop WITHOUT firing dragend (browsers often omit dragend when
        // Blazor reparents the moved DOM node during drop)
        list.Find(".block-list-item[aria-label='Q: Alpha?']").DragStart(new DragEventArgs());
        Assert.Contains("is-dragsource", list.Find(".block-list-item[aria-label='Q: Alpha?']").ClassName);

        list.Find(".block-list-item[aria-label='Q: Bravo?']").DragEnter(new DragEventArgs());
        list.Find(".block-list-item[aria-label='Q: Bravo?']").Drop(new DragEventArgs());

        list.WaitForAssertion(() => Assert.Equal(
            ["Q: Bravo?", "Q: Alpha?"],
            list.FindAll(".block-list-item").Select(r => r.GetAttribute("aria-label"))));
        Assert.Empty(list.FindAll(".block-list-item.is-dragsource"));

        // Firefox requires synchronous dataTransfer.setData inside a native dragstart listener
        var js = File.ReadAllText(Path.Combine(BlockListDropZoneTests.RepositoryRoot(),
            "ZauberCMS.Components", "Editors", "BlockListEditorProperty.razor.js"));
        Assert.Contains("dragstart", js, StringComparison.Ordinal);
        Assert.Contains("setData('text/plain'", js, StringComparison.Ordinal);
        Assert.Contains("effectAllowed = 'move'", js, StringComparison.Ordinal);
    }
}
