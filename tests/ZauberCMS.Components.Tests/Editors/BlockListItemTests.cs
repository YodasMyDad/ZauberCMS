using Bunit;
using Microsoft.Extensions.DependencyInjection;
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
}
