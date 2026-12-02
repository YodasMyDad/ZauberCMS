using Microsoft.Extensions.Localization;
using ZauberCMS.Core.Localization;
using ZauberCMS.RTE.Models;
using ZauberCMS.RTE.Services;

namespace ZauberCMS.Components.Editors.ToolbarItems;

/// <summary>
/// The ZauberCMS editor's block format menu (<see cref="ToolbarItemIds.Headings"/>: paragraph, headings and code block),
/// in place of ZauberCMS.RTE's own, which the editor replaces by its id (a later item with the same id wins; a site's
/// own item still replaces this one). The package's button shows the block the cursor is in ("Paragraph", "H2") but is
/// named "Headings", so its visible text is not part of its name (ZA-654, WCAG 2.5.3, axe
/// <c>label-content-name-mismatch</c>). This one is named by what it shows first: "Paragraph, headings". The block is
/// the editor's state the toolbar gives it before the button is drawn (<see cref="IsEnabled"/>, <see cref="IsActive"/>),
/// and the text shown is the label of the editor's own item for that block (<see cref="IToolbarItemCatalog"/>), so a
/// site's replacement of a heading item is named by its own label. Everything else is the package's item's.
/// </summary>
internal sealed class HeadingsToolbarItem(IToolbarItemCatalog catalog, IStringLocalizer<ZauberText> text) : ToolbarItemBase
{
    // The block each of the menu's items makes, as the package's block items have it (paragraph p, the headings h1-h6,
    // the code block pre); the button shows the first whose block the cursor is in
    private static readonly (string Id, string Block)[] Blocks =
    [
        (ToolbarItemIds.Paragraph, "p"),
        (ToolbarItemIds.Heading1, "h1"), (ToolbarItemIds.Heading2, "h2"), (ToolbarItemIds.Heading3, "h3"),
        (ToolbarItemIds.Heading4, "h4"), (ToolbarItemIds.Heading5, "h5"), (ToolbarItemIds.Heading6, "h6"),
        (ToolbarItemIds.CodeBlock, "pre")
    ];

    private const string HeadingIcon =
        "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" " +
        "stroke-linecap=\"round\" stroke-linejoin=\"round\" aria-hidden=\"true\" focusable=\"false\"><path d=\"M6 4v16M18 4v16M6 12h12\"/></svg>";

    private EditorState? _state;
    private Dictionary<string, string>? _labels;

    public override string Id => ToolbarItemIds.Headings;

    /// <summary>The block shown on the button, then what the button is: "Paragraph, headings"; "Headings" with none shown.</summary>
    public override string Label => ShownBlock() is { } shown
        ? text["editors_rteHeadingsNamed", shown]
        : text["editors_rteHeadings"];

    public override string Tooltip => text["editors_rteHeadingsTooltip"];

    public override string IconSvg => HeadingIcon;

    public override bool IsToggle => true;

    public override ToolbarItemKind Kind => ToolbarItemKind.Dropdown;

    public override IReadOnlyList<string> ChildItemIds { get; } = [.. Blocks.Select(b => b.Id)];

    public override bool IsEnabled(EditorState state)
    {
        _state = state;
        return base.IsEnabled(state);
    }

    public override bool IsActive(EditorState state)
    {
        _state = state;
        return state.HeadingLevel > 0 || state.BlockType == "pre";
    }

    // The menu's items do the work; the button only opens them
    public override Task ExecuteAsync(IEditorApi api, CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>The label of the menu's item for the block the cursor is in, as the package's button shows it; null for none.</summary>
    internal string? ShownBlock()
    {
        if (_state?.BlockType is not { Length: > 0 } block)
        {
            return null;
        }

        var id = Blocks.FirstOrDefault(b => string.Equals(b.Block, block, StringComparison.Ordinal)).Id;
        if (id == null)
        {
            return null;
        }

        if (_labels == null)
        {
            _labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in catalog.GetItems())
            {
                _labels.TryAdd(item.Id, item.Label);
            }
        }

        return _labels.TryGetValue(id, out var label) && !string.IsNullOrWhiteSpace(label) ? label : null;
    }
}
