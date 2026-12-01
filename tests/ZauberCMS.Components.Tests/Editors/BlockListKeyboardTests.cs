using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Radzen;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Services;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// ZA-318 (1) and ZP-025 (Roadmap D210–D213): the Block List is used with the keyboard. Each block is a group named by
/// its label (its element type's template, else its name) with "Move … up/down", "Edit …" and "Delete …" buttons
/// named with it, the first block cannot move up and the last cannot move down, the place between two blocks is a
/// button ("Add a block before …"), an unpublished block says so in words, and the list has a status region for
/// what a move or a removal did.
/// </summary>
public class BlockListKeyboardTests
{
    private static readonly Guid FaqTypeId = Guid.NewGuid();
    private static readonly Guid PlainTypeId = Guid.NewGuid();
    private static readonly Guid QuestionPropertyId = Guid.NewGuid();

    private static ContentType FaqType => new()
    {
        Id = FaqTypeId, Name = "FAQ item", Alias = "faqItem", IsElementType = true, BlockLabel = "Q: {{ question }}",
        ContentProperties = [new PropertyType { Id = QuestionPropertyId, Alias = "question", Name = "Question", ComponentAlias = "ZauberCMS.Textbox" }]
    };

    private static ContentType PlainType => new()
    {
        Id = PlainTypeId, Name = "Text", Alias = "text", IsElementType = true
    };

    private static Content Block(Guid typeId, string name, string? question, bool published = true) => new()
    {
        Name = name, ContentTypeId = typeId, IsNestedContent = true, Published = published,
        PropertyData = question == null
            ? []
            : [new ContentPropertyValue { Alias = "question", ContentTypePropertyId = QuestionPropertyId, Value = question }]
    };

    private static Task<string> RenderListAsync(params Content[] blocks) =>
        AdminRenderer.RenderAsync<BlockListEditorProperty>(services =>
        {
            services.AddSingleton<DialogService>();
            services.AddSingleton<NotificationService>();
            services.AddScoped<ExtensionManager>();
            services.AddScoped<IBlockLabelService, BlockLabelService>();
            // The labels' cache (compositions): these element types have none, so it reads straight through
            services.AddSingleton(Fake<ZauberCMS.Core.Shared.Services.ICacheService>.Create((_, args) =>
                ((Delegate)args![1]!).DynamicInvoke()));
            services.AddSingleton(Fake<IContentService>.Create((method, _) => method.Name switch
            {
                nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(
                    new PaginatedList<ContentType> { Items = [FaqType, PlainType] }),
                nameof(IContentService.QueryContentAsync) => Task.FromResult(
                    new PaginatedList<Content> { Items = blocks }),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));
        }, new Dictionary<string, object?>
        {
            [nameof(BlockListEditorProperty.Value)] = JsonSerializer.Serialize(blocks.Select(b => b.Id)),
            [nameof(BlockListEditorProperty.Settings)] = "{}",
            [nameof(BlockListEditorProperty.PropertyAlias)] = "faqs"
        });

    private static string ButtonNamed(string html, string name)
    {
        var button = Regex.Match(html, $"<button [^>]*aria-label=\"{Regex.Escape(name)}\"[^>]*>").Value;
        Assert.False(button.Length == 0, $"No button named \"{name}\"");
        return button;
    }

    [Fact]
    public async Task ZA318_each_block_is_a_group_named_by_its_label_with_named_move_edit_and_delete_buttons()
    {
        var first = Block(FaqTypeId, "Block one", "Opening hours?");
        var second = Block(FaqTypeId, "Block two", "Parking?");
        var html = await RenderListAsync(first, second);

        // The label is the template with the value as text, shown above the preview and naming the block's group
        Assert.Contains("role=\"group\" aria-label=\"Q: Opening hours?\"", html);
        Assert.Contains(">Q: Parking?</span>", html);
        Assert.DoesNotContain("aria-label=\"Edit Block one\"", html);

        ButtonNamed(html, "Edit Q: Opening hours?");
        ButtonNamed(html, "Delete Q: Parking?");
        Assert.Contains("disabled", ButtonNamed(html, "Move Q: Opening hours? up"));
        Assert.DoesNotContain("disabled", ButtonNamed(html, "Move Q: Opening hours? down"));
        Assert.DoesNotContain("disabled", ButtonNamed(html, "Move Q: Parking? up"));
        Assert.Contains("disabled", ButtonNamed(html, "Move Q: Parking? down"));
    }

    [Fact]
    public async Task ZA318_the_places_between_blocks_are_buttons_named_by_the_block_they_come_before()
    {
        var html = await RenderListAsync(Block(FaqTypeId, "Block one", "Opening hours?"),
            Block(FaqTypeId, "Block two", "Parking?"));

        Assert.Contains("block-drop-zone", ButtonNamed(html, "Add a block before Q: Opening hours?"));
        Assert.Contains("block-drop-zone", ButtonNamed(html, "Add a block before Q: Parking?"));
        Assert.DoesNotContain("<div class=\"block-drop-zone", html);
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

    // ZA-656: at 390 wide a block's label wrapped one letter a line: the buttons beside it took the row and the label
    // column was squeezed to almost nothing. The label keeps one line, cut with an ellipsis (its full text the tooltip),
    // and below 768 the buttons wrap under the label and preview. The layout is CSS, so its rules are read; a browser
    // check comes with the snapshots.
    [Fact]
    public async Task ZA656_a_narrow_block_row_keeps_its_label_on_one_line_and_wraps_its_buttons_under_it()
    {
        var html = await RenderListAsync(Block(FaqTypeId, "Block one", "Opening hours?"));

        var name = Regex.Match(html, "<span class=\"block-list-item-name[^\"]*\"[^>]*>").Value;
        Assert.Contains("zauber-truncate", name);
        Assert.Contains("title=\"Q: Opening hours?\"", name);

        var css = Regex.Replace(File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Editors",
            "Components", "BlockListItem.razor.css")), @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
        // The label column may shrink below its content, and the label is never broken a letter a line
        Assert.Matches(@"\.block-list-item-preview\s*\{[^}]*min-width:\s*0", css);
        Assert.DoesNotMatch(@"\.block-list-item-name\s*\{[^}]*overflow-wrap:\s*anywhere", css);
        // Below 768 the row wraps: the label and preview fill the line beside the handle, the buttons go under them
        var narrow = Regex.Match(css, @"@media \(max-width: 768px\)\s*\{(?<rules>(?:[^{}]*\{[^}]*\})*)\s*\}").Groups["rules"].Value;
        Assert.Matches(@"\.block-list-item-frame\s*\{[^}]*flex-wrap:\s*wrap", narrow);
        Assert.Matches(@"\.block-list-item-preview\s*\{[^}]*flex-basis:\s*calc\(100%", narrow);
        Assert.Matches(@"\.block-list-item-preview \+ \*\s*\{[^}]*margin-inline-start:\s*auto", narrow);
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ZauberCMS.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("ZauberCMS.sln not found above the test output.");
    }
}
