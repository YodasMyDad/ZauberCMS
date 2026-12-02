using System.Text.Json;
using System.Text.RegularExpressions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Radzen;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Components;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Services;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// ZA-318 (1) and ZP-025 (Roadmap D210–D213), redesigned in UI redesign R4.1 and R4.15: the Block List is used with the
/// keyboard. Each block is a group named by its label (its element type's template, else its name) with a handle
/// ("Move … Press Space to lift"), "Edit …" and a ⋮ "Actions for …" menu (Edit, Move up, Move down, Delete…; the
/// first block has no Move up and the last no Move down), the place before each block is a button ("Add a block before
/// …"), an unpublished block says so in words, and the list has a status region for what a move or a removal did.
/// Space on the handle lifts the block, the arrows move it, Space drops it and Escape puts it back.
/// </summary>
public class BlockListKeyboardTests
{
    internal static readonly Guid FaqTypeId = Guid.NewGuid();
    internal static readonly Guid PlainTypeId = Guid.NewGuid();
    private static readonly Guid QuestionPropertyId = Guid.NewGuid();

    internal static ContentType FaqType => new()
    {
        Id = FaqTypeId, Name = "FAQ item", Alias = "faqItem", IsElementType = true, BlockLabel = "Q: {{ question }}",
        Description = "A question with its answer",
        ContentProperties = [new PropertyType { Id = QuestionPropertyId, Alias = "question", Name = "Question", ComponentAlias = "ZauberCMS.Textbox" }]
    };

    internal static ContentType PlainType => new()
    {
        Id = PlainTypeId, Name = "Text", Alias = "text", IsElementType = true
    };

    internal static Content Block(Guid typeId, string name, string? question, bool published = true) => new()
    {
        Name = name, ContentTypeId = typeId, IsNestedContent = true, Published = published,
        PropertyData = question == null
            ? []
            : [new ContentPropertyValue { Alias = "question", ContentTypePropertyId = QuestionPropertyId, Value = question }]
    };

    /// <summary>What the list is given: the element types, the blocks, the labels and discovery.</summary>
    internal static void AddListServices(IServiceCollection services, Content[] blocks)
    {
        services.AddScoped<ExtensionManager>();
        services.AddScoped<IBlockLabelService, BlockLabelService>();
        // The labels' cache (compositions): these element types have none, so it reads straight through
        services.AddSingleton(Fake<ZauberCMS.Core.Shared.Services.ICacheService>.Create((_, args) =>
            ((Delegate)args![1]!).DynamicInvoke()));
        services.AddSingleton(Fake<IContentService>.Create((method, args) => method.Name switch
        {
            nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(
                new PaginatedList<ContentType> { Items = [FaqType, PlainType] }),
            nameof(IContentService.QueryContentAsync) => Task.FromResult(new PaginatedList<Content>
            {
                Items = blocks.Where(b => ((ZauberCMS.Core.Content.Parameters.QueryContentParameters)args![0]!).Ids.Contains(b.Id)).ToList()
            }),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
    }

    private static Task<string> RenderListAsync(params Content[] blocks) =>
        AdminRenderer.RenderAsync<BlockListEditorProperty>(services =>
        {
            services.AddRadzenComponents();
            AddListServices(services, blocks);
        }, new Dictionary<string, object?>
        {
            [nameof(BlockListEditorProperty.Value)] = JsonSerializer.Serialize(blocks.Select(b => b.Id)),
            [nameof(BlockListEditorProperty.Settings)] = "{}",
            [nameof(BlockListEditorProperty.PropertyAlias)] = "faqs"
        });

    internal static string ButtonNamed(string html, string name)
    {
        var button = Regex.Match(html, $"<button [^>]*aria-label=\"{Regex.Escape(name)}\"[^>]*>").Value;
        Assert.False(button.Length == 0, $"No button named \"{name}\"");
        return button;
    }

    [Fact]
    public async Task ZA318_each_block_is_a_group_named_by_its_label_with_a_named_handle_edit_and_menu()
    {
        var first = Block(FaqTypeId, "Block one", "Opening hours?");
        var second = Block(FaqTypeId, "Block two", "Parking?");
        var html = await RenderListAsync(first, second);

        // The label is the template with the value as text, naming the block's group; the meta line is the type's
        // name and description (RV-35)
        Assert.Contains("role=\"group\" aria-label=\"Q: Opening hours?\"", html);
        Assert.Contains(">Q: Parking?</span>", html);
        Assert.Contains(">FAQ item</span>", html);
        Assert.Contains(">A question with its answer</span>", html);
        Assert.DoesNotContain("aria-label=\"Edit Block one\"", html);

        ButtonNamed(html, "Edit Q: Opening hours?");
        Assert.Contains("aria-pressed=\"false\"", ButtonNamed(html, "Move Q: Opening hours?. Press Space to lift"));
        var menu = ButtonNamed(html, "Actions for Q: Parking?");
        Assert.Contains("aria-haspopup=\"menu\"", menu);
        Assert.Contains("aria-expanded=\"false\"", menu);
        // The handle says how it moves the block
        Assert.Matches("<p id=\"blockGrabHelp[0-9a-f]{32}\" class=\"zauber-visually-hidden\"[^>]*>Space lifts the block. Arrow keys move it. Space drops it. Escape cancels.</p>", html);
        // Rows start closed: no preview until a row is opened (R4.5)
        Assert.DoesNotContain("block-list-item-body", html);
        Assert.Contains("aria-expanded=\"false\"", ButtonNamed(html, "Expand Q: Opening hours?"));
    }

    [Fact]
    public void ZA318_the_menu_has_edit_moves_and_delete_with_no_move_past_the_ends()
    {
        using var context = new AdminTestContext();
        string Items(int index, int count) => string.Join(", ", context.Render<BlockListItem>(p => p
                .Add(x => x.Content, Block(FaqTypeId, "Block", "Q"))
                .Add(x => x.ContentType, FaqType)
                .Add(x => x.Index, index)
                .Add(x => x.Count, count)
                .Add(x => x.OnEdit, _ => { })
                .Add(x => x.OnDelete, _ => { })
                .Add(x => x.OnMoveUp, _ => { })
                .Add(x => x.OnMoveDown, _ => { }))
            .Instance.MenuItems().Select(i => $"{i.Text}:{i.Group}"));

        // RV-35: Edit, then Move up and Move down, then Delete… in red (no Copy, no "Move to position…")
        Assert.Equal("Edit:Create, Move up:Organise, Move down:Organise, Delete…:Destructive", Items(1, 3));
        Assert.Equal("Edit:Create, Move down:Organise, Delete…:Destructive", Items(0, 3));
        Assert.Equal("Edit:Create, Move up:Organise, Delete…:Destructive", Items(2, 3));
        Assert.Equal("Edit:Create, Delete…:Destructive", Items(0, 1));
    }

    [Fact]
    public async Task ZA318_the_places_between_blocks_are_buttons_named_by_the_block_they_come_before()
    {
        var html = await RenderListAsync(Block(FaqTypeId, "Block one", "Opening hours?"),
            Block(FaqTypeId, "Block two", "Parking?"));

        // Named by its text, hidden but read (the pill's "Add here" is aria-hidden), not by aria-label: the name need
        // not hold the pill's words (axe label-content-name-mismatch)
        foreach (var name in new[] { "Add a block before Q: Opening hours?", "Add a block before Q: Parking?" })
        {
            Assert.Matches($"<button type=\"button\" class=\"block-drop-zone insert-mode\" title=\"{Regex.Escape(name)}\"[^>]*><span class=\"zauber-visually-hidden\"[^>]*>{Regex.Escape(name)}</span>", html);
        }

        Assert.DoesNotContain("aria-label=\"Add a block before", html);
        Assert.Contains(">Add here</span>", html);
        // None after the last block: Add block is there (guide §8.3), secondary, with its text
        Assert.Equal(2, Regex.Count(html, "<button [^>]*class=\"block-drop-zone"));
        Assert.Matches("<button [^>]*rz-variant-outlined[^>]*>.*?Add block", html);
        // What a move or a removal did is read from the list's status region
        Assert.Matches("<div class=\"zauber-visually-hidden\" role=\"status\" aria-live=\"polite\" aria-atomic=\"true\"[^>]*>", html);
    }

    [Fact]
    public async Task ZP025_a_block_without_a_label_is_named_by_its_name_and_an_empty_label_falls_back_to_it()
    {
        var html = await RenderListAsync(Block(PlainTypeId, "Intro text", null),
            Block(FaqTypeId, "Block two", question: null));

        ButtonNamed(html, "Edit Intro text");
        // The template names a property that has no value yet: the block's name says more than "Q:"
        ButtonNamed(html, "Edit Block two");
        Assert.DoesNotContain("aria-label=\"Edit Q:", html);
    }

    [Fact]
    public async Task ZA318_an_unpublished_block_says_so_in_words_and_its_edit_button_is_described_by_it()
    {
        var draft = Block(FaqTypeId, "Block one", "Opening hours?", published: false);
        var html = await RenderListAsync(draft);

        var id = $"blockUnpublished{draft.Id:N}";
        // (a scoped style's attribute may follow the id)
        Assert.Matches($"id=\"{id}\"[^>]*>Unpublished</span>", html);
        Assert.Contains($"aria-describedby=\"{id}\"", ButtonNamed(html, "Edit Q: Opening hours?"));
    }

    [Fact]
    public async Task ZP025_a_label_is_text_so_markup_in_a_value_is_never_rendered()
    {
        var html = await RenderListAsync(Block(FaqTypeId, "Block one", "<img src=x onerror=alert(1)><b>Bold</b> &amp; plain"));

        Assert.DoesNotContain("<img src=x", html);
        Assert.DoesNotContain("<b>Bold", html);
        Assert.Contains("role=\"group\" aria-label=\"Q: Bold &amp; plain\"", html);
    }

    /// <summary>
    /// R4.15 (bl-00b "Keyboard lifted", bl-08's callout): Space (a click of no pointer) on the handle lifts the block,
    /// the arrows move it (each move written to the value and announced), Space drops it and Escape puts it back where it
    /// was lifted from. A pointer's click on the handle lifts nothing: the pointer drags.
    /// </summary>
    [Fact]
    public void Space_lifts_arrows_move_escape_cancels()
    {
        using var context = new AdminTestContext();
        var a = Block(FaqTypeId, "A", "Alpha?");
        var b = Block(FaqTypeId, "B", "Bravo?");
        var c = Block(FaqTypeId, "C", "Charlie?");
        AddListServices(context.Services, [a, b, c]);
        var value = JsonSerializer.Serialize(new[] { a.Id, b.Id, c.Id });
        var list = context.Render<BlockListEditorProperty>(p => p
            .Add(x => x.Value, value)
            .Add(x => x.Settings, "{}")
            .Add(x => x.ValueChanged, v => value = v));
        list.WaitForAssertion(() => Assert.Equal(3, list.FindAll(".block-list-item-handle").Count));

        IReadOnlyList<string> Order() => list.FindAll(".block-list-item").Select(r => r.GetAttribute("aria-label")!).ToList();
        string Status() => list.Find("[role=status][aria-live=polite]").TextContent.Trim();
        AngleSharp.Dom.IElement Handle(string label) =>
            list.Find($".block-list-item[aria-label='{label}'] .block-list-item-handle");

        // A pointer's click does not lift
        Handle("Q: Alpha?").Click(new MouseEventArgs { Detail = 1 });
        Assert.Equal("false", Handle("Q: Alpha?").GetAttribute("aria-pressed"));

        // Space lifts: the handle is pressed, the meta line says how to move it, and it is announced
        Handle("Q: Alpha?").Click(new MouseEventArgs { Detail = 0 });
        Assert.Equal("true", Handle("Q: Alpha?").GetAttribute("aria-pressed"));
        Assert.Contains("is-lifted", list.Find(".block-list-item[aria-label='Q: Alpha?']").ClassName);
        Assert.Equal("Lifted. ↑ ↓ to move, Space to drop, Esc to cancel",
            list.Find(".block-list-item[aria-label='Q: Alpha?'] .block-list-item-meta").TextContent.Trim());
        Assert.StartsWith("Q: Alpha? lifted.", Status());
        // A lifted block is not dragged by the pointer
        Assert.Equal("false", list.Find(".block-list-item[aria-label='Q: Alpha?']").GetAttribute("draggable"));

        // The arrows move it, the value follows, the move is said
        Handle("Q: Alpha?").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        list.WaitForAssertion(() => Assert.Equal(["Q: Bravo?", "Q: Alpha?", "Q: Charlie?"], Order()));
        Assert.Equal(JsonSerializer.Serialize(new[] { b.Id, a.Id, c.Id }), value);
        Assert.Equal("Q: Alpha? moved to position 2 of 3", Status());
        Handle("Q: Alpha?").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        list.WaitForAssertion(() => Assert.Equal(["Q: Bravo?", "Q: Charlie?", "Q: Alpha?"], Order()));
        // Past the end it stays
        Handle("Q: Alpha?").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        Assert.Equal(["Q: Bravo?", "Q: Charlie?", "Q: Alpha?"], Order());

        // Escape puts it back where it was lifted from, and lets it go
        Handle("Q: Alpha?").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        list.WaitForAssertion(() => Assert.Equal(["Q: Alpha?", "Q: Bravo?", "Q: Charlie?"], Order()));
        Assert.Equal(JsonSerializer.Serialize(new[] { a.Id, b.Id, c.Id }), value);
        Assert.Equal("false", Handle("Q: Alpha?").GetAttribute("aria-pressed"));
        Assert.Equal("Q: Alpha? put back at position 1 of 3", Status());

        // Lift, move up from the bottom, drop with Space: it stays where it was dropped
        Handle("Q: Charlie?").Click(new MouseEventArgs { Detail = 0 });
        Handle("Q: Charlie?").KeyDown(new KeyboardEventArgs { Key = "ArrowUp" });
        list.WaitForAssertion(() => Assert.Equal(["Q: Alpha?", "Q: Charlie?", "Q: Bravo?"], Order()));
        Handle("Q: Charlie?").KeyDown(new KeyboardEventArgs { Key = " " });
        Assert.Equal("false", Handle("Q: Charlie?").GetAttribute("aria-pressed"));
        Assert.Equal(JsonSerializer.Serialize(new[] { a.Id, c.Id, b.Id }), value);
        Assert.Equal("Q: Charlie? dropped at position 2 of 3", Status());
        // The key's own click after the drop (where the script did not keep it) does not lift it again
        Handle("Q: Charlie?").Click(new MouseEventArgs { Detail = 0 });
        Assert.Equal("false", Handle("Q: Charlie?").GetAttribute("aria-pressed"));
        // Tab drops it too, where it is
        Handle("Q: Charlie?").Click(new MouseEventArgs { Detail = 0 });
        Assert.Equal("true", Handle("Q: Charlie?").GetAttribute("aria-pressed"));
        Handle("Q: Charlie?").KeyDown(new KeyboardEventArgs { Key = "Tab" });
        Assert.Equal("false", Handle("Q: Charlie?").GetAttribute("aria-pressed"));
        Assert.Equal(JsonSerializer.Serialize(new[] { a.Id, c.Id, b.Id }), value);

        // Alt+↑ on any of the row's buttons moves it too (the simple route), without lifting
        list.Find("button[aria-label='Edit Q: Bravo?']")
            .KeyDown(new KeyboardEventArgs { Key = "ArrowUp", AltKey = true });
        list.WaitForAssertion(() => Assert.Equal(["Q: Alpha?", "Q: Bravo?", "Q: Charlie?"], Order()));
        Assert.Equal("Q: Bravo? moved to position 2 of 3", Status());
    }

    /// <summary>R4.5: each row opens and closes on its own; the list's one toggle says "Collapse all" while any row is
    /// open, else "Expand all"; the order never changes and nothing is written to the value.</summary>
    [Fact]
    public void Rows_open_one_at_a_time_and_all_together_keeping_their_order()
    {
        using var context = new AdminTestContext();
        var a = Block(FaqTypeId, "A", "Alpha?");
        var b = Block(PlainTypeId, "Intro", null);
        AddListServices(context.Services, [a, b]);
        var value = JsonSerializer.Serialize(new[] { a.Id, b.Id });
        var changed = 0;
        var list = context.Render<BlockListEditorProperty>(p => p
            .Add(x => x.Value, value)
            .Add(x => x.Settings, "{}")
            .Add(x => x.ValueChanged, _ => changed++));
        list.WaitForAssertion(() => Assert.Equal(2, list.FindAll(".block-list-item").Count));
        AngleSharp.Dom.IElement Bulk() => list.Find(".block-list-bulk .rz-button-text");

        Assert.Equal("Expand all", Bulk().TextContent.Trim());
        list.Find("button[aria-label='Expand Intro']").Click();
        list.WaitForAssertion(() => Assert.Single(list.FindAll(".block-list-item-body")));
        Assert.Equal("true", list.Find("button[aria-label='Collapse Intro']").GetAttribute("aria-expanded"));
        Assert.Equal("Collapse all", Bulk().TextContent.Trim());

        list.Find(".block-list-bulk").Click();
        Assert.Empty(list.FindAll(".block-list-item-body"));
        Assert.Equal("Expand all", Bulk().TextContent.Trim());
        list.Find(".block-list-bulk").Click();
        list.WaitForAssertion(() => Assert.Equal(2, list.FindAll(".block-list-item-body").Count));
        Assert.Equal(["Q: Alpha?", "Intro"], list.FindAll(".block-list-item").Select(r => r.GetAttribute("aria-label")));
        Assert.Equal(0, changed);
    }

    // ZA-656: at 390 wide a block's label wrapped one letter a line: the buttons beside it took the row and the label
    // column was squeezed to almost nothing. The label keeps one line, cut with an ellipsis (its full text the tooltip),
    // and the label column may shrink below its content. The layout is CSS, so its rules are read; a browser check comes
    // with the snapshots.
    [Fact]
    public async Task ZA656_a_narrow_block_row_keeps_its_label_on_one_line()
    {
        var html = await RenderListAsync(Block(FaqTypeId, "Block one", "Opening hours?"));

        var name = Regex.Match(html, "<span class=\"block-list-item-name[^\"]*\"[^>]*>").Value;
        Assert.Contains("zauber-truncate", name);
        Assert.Contains("title=\"Q: Opening hours?\"", name);

        var css = Regex.Replace(File.ReadAllText(Path.Combine(BlockListDropZoneTests.RepositoryRoot(), "ZauberCMS.Components",
            "Editors", "Components", "BlockListItem.razor.css")), @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
        Assert.Matches(@"\.block-list-item-text\s*\{[^}]*min-width:\s*0", css);
        Assert.DoesNotMatch(@"\.block-list-item-name\s*\{[^}]*overflow-wrap:\s*anywhere", css);
        // Below 768 the toggle and Settings (in the ⋮ menu) leave the row, so the label keeps its room
        var narrow = Regex.Match(css, @"@media \(max-width: 768px\)\s*\{(?<rules>(?:[^{}]*\{[^}]*\})*)\s*\}").Groups["rules"].Value;
        Assert.Matches(@"\.block-list-item-toggle,[^{]*\.block-list-item-settings\s*\{[^}]*display:\s*none", narrow);
    }

    [Fact]
    public void Alt_arrow_on_settings_button_keeps_focus_on_settings()
    {
        using var context = new AdminTestContext();
        var movedDown = false;
        var row = context.Render<BlockListItem>(p => p
            .Add(x => x.Content, Block(FaqTypeId, "The studio", null))
            .Add(x => x.ContentType, FaqType)
            .Add(x => x.Index, 0)
            .Add(x => x.Count, 2)
            .Add(x => x.ShowSettings, true)
            .Add(x => x.OnEdit, _ => { })
            .Add(x => x.OnSettings, _ => { })
            .Add(x => x.OnMoveDown, _ => movedDown = true));

        row.Find("button[aria-label='Settings for The studio']")
            .KeyDown(new KeyboardEventArgs { Key = "ArrowDown", AltKey = true });

        Assert.True(movedDown);
        Assert.Equal(BlockListItem.FocusTarget.Settings, row.Instance.MoveFocus);
    }

    [Fact]
    public void Mobile_child_links_are_44px_and_readonly_list_loads_space_scroll_guard()
    {
        // ZA-1375: at ≤768px, nested child links (.block-list-child) must meet the 44px touch target
        var css = Regex.Replace(File.ReadAllText(Path.Combine(BlockListDropZoneTests.RepositoryRoot(), "ZauberCMS.Components",
            "Editors", "BlockListEditorProperty.razor.css")), @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
        var narrow = Regex.Match(css, @"@media \(max-width: 768px\)\s*\{(?<rules>(?:[^{}]*\{[^}]*\})*)\s*\}").Groups["rules"].Value;
        Assert.Matches(@"\.block-list-child\s*\{[^}]*min-height:\s*var\(--zauber-size-touch-target\)", narrow);

        // ZA-1383: read-only block list still starts its JS module so Space on Open / child <a role="button"> does not scroll
        using var context = new AdminTestContext();
        var block = Block(FaqTypeId, "Block one", "Opening hours?");
        AddListServices(context.Services, [block]);
        var list = context.Render<BlockListEditorProperty>(p => p
            .Add(x => x.Value, JsonSerializer.Serialize(new[] { block.Id }))
            .Add(x => x.Settings, "{}")
            .Add(x => x.ReadOnly, true));
        list.WaitForAssertion(() => Assert.Single(list.FindAll(".block-list-item")));

        Assert.Contains(context.JSInterop.Invocations, inv =>
            inv.Identifier == "import" &&
            inv.Arguments.Any(a => a is string s && s.Contains("BlockListEditorProperty.razor.js", StringComparison.Ordinal)));

        var js = File.ReadAllText(Path.Combine(BlockListDropZoneTests.RepositoryRoot(), "ZauberCMS.Components",
            "Editors", "BlockListEditorProperty.razor.js"));
        Assert.Contains("a[role=\"button\"]", js, StringComparison.Ordinal);
    }
}
