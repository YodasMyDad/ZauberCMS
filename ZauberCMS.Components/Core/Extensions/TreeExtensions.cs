using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Localization;
using Radzen.Blazor;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Core.Extensions;

public static class TreeExtensions
{
    /// <summary>
    /// A tree node's text: its <c>Name</c>. For trees whose levels mix item types (a "Show more" row after the
    /// pages): Radzen's <c>TextProperty</c> reads the property as the first item's type and fails on the others.
    /// </summary>
    /// <remarks>A "Show more" row has no text here: the templates show it in the admin's language, and
    /// <see cref="TreeNodeText(IStringLocalizer{ZauberText})"/> gives it.</remarks>
    public static string TreeNodeText(object item) => item switch
    {
        TreeLoadMore => string.Empty,
        Content.Models.Content content => content.Name ?? string.Empty,
        Media.Models.Media media => media.Name ?? string.Empty,
        _ => item.GetType().GetProperty("Name")?.GetValue(item)?.ToString() ?? string.Empty
    };

    /// <summary>As <see cref="TreeNodeText(object)"/>, with a "Show more" row's text in the admin's language.</summary>
    public static Func<object, string> TreeNodeText(IStringLocalizer<ZauberText> text) =>
        item => item is TreeLoadMore more ? text.ShowMoreText(more) : TreeNodeText(item);

    /// <summary>
    /// The text of a "Show more" row, "Show 100 more (250 not shown)", in the admin's language (ZA-270): a plural
    /// sentence by the next page's count, with the count not shown as a counted phrase of its own (D170, D172). A
    /// "Show previous" row (<see cref="TreeLoadMore.Previous"/>, ZA-417) says "Show 100 previous (250 not shown)".
    /// </summary>
    public static string ShowMoreText(this IStringLocalizer<ZauberText> text, TreeLoadMore more)
    {
        var notShown = text.Plural("shared_treeNotShown", more.NotShownCount).Value;
        return more.Previous
            ? text.Plural("shared_treeShowPrevious", more.NextCount, notShown).Value
            : text.Plural("shared_treeShowMore", more.NextCount, notShown).Value;
    }

    /// <summary>
    /// The attribute that marks a node with its item's id, so the tree can scroll to it (<c>BaseTree.ScrollToItemAsync</c>,
    /// ZA-417): the content, media and standard templates put it on their nodes (a <see cref="TreeStub"/> or
    /// <see cref="TreeBranch"/> by its <c>Id</c>, D340); a tree's own template puts it on an element of the node.
    /// </summary>
    public const string TreeItemAttribute = "data-zauber-tree-item";

    public static RenderFragment<T> CreateStandardTreeTemplate<T>() where T : class => StandardTreeTemplate<T>(null, null);

    /// <summary>
    /// As <see cref="CreateStandardTreeTemplate{T}()"/>, with a "Show more" row's text in the admin's language: for a tree
    /// that loads the row's page when the row is selected (the parameterless template shows the row without text).
    /// </summary>
    public static RenderFragment<T> CreateStandardTreeTemplate<T>(IStringLocalizer<ZauberText> text) where T : class =>
        StandardTreeTemplate<T>(null, text);

    /// <summary>
    /// As <see cref="CreateStandardTreeTemplate{T}()"/>, with a <see cref="TreeLoadMore"/> row shown as a button that
    /// calls <paramref name="loadMore"/>: choosing it does not select the row, so the selected node keeps its
    /// highlight (ZA-161).
    /// </summary>
    /// <param name="receiver">The tree component (it re-renders after the click).</param>
    /// <param name="loadMore">Loads the next page in the row's place.</param>
    /// <param name="text">The admin's text: the row says how many more there are in the admin's language.</param>
    public static RenderFragment<T> CreateStandardTreeTemplate<T>(object receiver, Func<TreeLoadMore, Task> loadMore,
        IStringLocalizer<ZauberText> text)
        where T : class => StandardTreeTemplate<T>(new LoadMoreHandler(receiver, loadMore, text), text);

    private static RenderFragment<T> StandardTreeTemplate<T>(LoadMoreHandler? loadMore, IStringLocalizer<ZauberText>? text)
        where T : class
    {
        return context => builder =>
        {
            var treeItem = context as RadzenTreeItem;
            switch (treeItem?.Value)
            {
                case TreeLoadMore more:
                    AddLoadMore(builder, more, loadMore, text);
                    break;
                case TreeStub treeStub:
                    builder.OpenComponent<RadzenIcon>(0);
                    builder.AddAttribute(1, "Icon", treeStub.Icon);
                    builder.AddAttribute(2, "class", "zauber-icon-muted");
                    builder.CloseComponent();
                    AddText(builder, treeStub.Name, treeStub.Id);
                    break;
                case TreeBranch branch:
                    builder.OpenComponent<RadzenIcon>(0);
                    builder.AddAttribute(1, "Icon", branch.Icon);
                    builder.AddAttribute(2, "class", "zauber-icon-muted");
                    builder.CloseComponent();
                    AddText(builder, branch.Name, branch.Id);
                    break;
            }
        };
    }

    public static RenderFragment<T> CreateContentTreeTemplate<T>() where T : class => ContentTreeTemplate<T>(null, null);

    /// <summary>
    /// As <see cref="CreateContentTreeTemplate{T}()"/>, with a "Show more" row's text in the admin's language: for a tree
    /// that loads the row's page when the row is selected (the parameterless template shows the row without text).
    /// </summary>
    public static RenderFragment<T> CreateContentTreeTemplate<T>(IStringLocalizer<ZauberText> text) where T : class =>
        ContentTreeTemplate<T>(null, text);

    /// <summary>
    /// As <see cref="CreateContentTreeTemplate{T}()"/>, with the "Show more" row as a button that calls
    /// <paramref name="loadMore"/> without selecting the row (ZA-161).
    /// </summary>
    /// <param name="receiver">The tree component (it re-renders after the click).</param>
    /// <param name="loadMore">Loads the next page in the row's place.</param>
    /// <param name="text">The admin's text: the row says how many more there are in the admin's language.</param>
    public static RenderFragment<T> CreateContentTreeTemplate<T>(object receiver, Func<TreeLoadMore, Task> loadMore,
        IStringLocalizer<ZauberText> text)
        where T : class => ContentTreeTemplate<T>(new LoadMoreHandler(receiver, loadMore, text), text);

    private static RenderFragment<T> ContentTreeTemplate<T>(LoadMoreHandler? loadMore, IStringLocalizer<ZauberText>? text)
        where T : class
    {
        return context => builder =>
        {
            var treeItem = context as RadzenTreeItem;
            if (treeItem?.Value is TreeLoadMore more)
            {
                AddLoadMore(builder, more, loadMore, text);
            }
            else if (treeItem?.Value is Content.Models.Content content)
            {
                // The draft's id is enough: trees don't load the draft itself
                var hasDraft = content.UnpublishedContent != null || content.UnpublishedContentId != null;
                // Not published as stored (no published version, a draft, or in the recycle bin): the icon is dimmed.
                // The name stays at full contrast (ZA-432).
                var pending = content.Deleted || hasDraft || !content.Published;

                if (!string.IsNullOrWhiteSpace(content.ContentType?.Icon))
                {
                    builder.OpenComponent<RadzenIcon>(0);
                    builder.AddAttribute(1, "Icon", content.ContentType.Icon);
                    // A page restricted to members is the danger colour on the icon (zauber-tree-restricted), not an
                    // inline colour. The weight is the muted icon. A page that is not published as stored is dimmed.
                    builder.AddAttribute(2, "class", content.ContentRoles.Count != 0
                        ? "zauber-icon-muted zauber-tree-restricted"
                        : "zauber-icon-muted");
                    if (pending)
                    {
                        builder.AddAttribute(30, "style", "opacity: 0.6;");
                    }

                    builder.CloseComponent();
                }

                // A sibling before the name span, so ZA-432's last span before the name text is still the name.
                // The same three states as the page and the list: published, unpublished changes, not published.
                // A binned page that is published with no draft has no mark (the bin is its own tree).
                var mark = hasDraft && content.Published
                    ? "zauber-status-mark zauber-status-warning"
                    : !content.Published
                        ? "zauber-status-mark zauber-status-neutral"
                        : !content.Deleted
                            ? "zauber-status-mark zauber-status-success"
                            : null;
                if (mark != null)
                {
                    builder.OpenElement(40, "span");
                    builder.AddAttribute(41, "class", mark);
                    builder.AddAttribute(42, "aria-hidden", "true");
                    builder.CloseElement();
                }

                // The name of a page that is not published as it is is italic at full contrast (zauber-tree-pending),
                // its icon dimmed. Dimming the name was 3.3:1, under WCAG's 4.5:1 (axe: color-contrast; ZA-432, D284)
                builder.OpenElement(3, "span");
                if (pending)
                {
                    builder.AddAttribute(31, "class", "zauber-tree-pending");
                }

                builder.AddAttribute(4, "style",
                    "display: inline-block; white-space: nowrap; overflow: hidden; text-overflow: ellipsis;");
                // The tree scrolls to the page shown by it (ZA-417)
                builder.AddAttribute(5, TreeItemAttribute, content.Id.ToString("D"));
                builder.AddContent(6, content.Name); // the text
                // The state in words too, for a screen reader (the italics are seen only, ZA-439): a page in the
                // recycle bin is in the bin's own tree
                if (text != null && !content.Deleted && (hasDraft || !content.Published))
                {
                    builder.OpenElement(7, "span");
                    builder.AddAttribute(8, "class", "rz-sr-only");
                    builder.AddContent(9, content.Published
                        ? text["trees_pageHasUnpublishedChanges"].Value
                        : text["trees_pageUnpublished"].Value);
                    builder.CloseElement();
                }

                builder.CloseElement();
            }
        };
    }

    /// <summary>A node's text in a span of its own: the tree item's accessible name is read from it. With an item's id,
    /// the span marks the node with it (<see cref="TreeItemAttribute"/>).</summary>
    private static void AddText(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder, string? text,
        Guid? itemId = null)
    {
        builder.OpenElement(20, "span");
        if (itemId != null)
        {
            builder.AddAttribute(21, TreeItemAttribute, itemId.Value.ToString("D"));
        }

        builder.AddContent(22, text);
        builder.CloseElement();
    }

    /// <summary>What a "Show more" button calls, the component that re-renders after it, and the admin's text.</summary>
    private sealed record LoadMoreHandler(object Receiver, Func<TreeLoadMore, Task> LoadMore,
        IStringLocalizer<ZauberText> Text);

    /// <summary>
    /// The "Show more" row of a node shown a page at a time (Roadmap D26). With a handler it is a button whose click
    /// stops at the button, so the tree never selects the row (ZA-161). Without one, the tree's change handler loads
    /// the page when the row is selected; the keyboard still selects it, so trees handle both.
    /// </summary>
    private static void AddLoadMore(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder,
        TreeLoadMore more, LoadMoreHandler? loadMore, IStringLocalizer<ZauberText>? text)
    {
        if (loadMore != null)
        {
            builder.OpenElement(0, "button");
            builder.AddAttribute(1, "type", "button");
            // Not a Tab stop inside the tree: the arrow keys reach the row and Enter selects it, which loads too
            builder.AddAttribute(2, "tabindex", "-1");
            builder.AddAttribute(3, "class", "zauber-tree-load-more");
            builder.AddAttribute(4, "style",
                "display: inline-flex; align-items: center; gap: 0.25rem; padding: 0; border: 0; background: none; " +
                "font: inherit; color: var(--rz-primary); white-space: nowrap; cursor: pointer;");
            builder.AddAttribute(5, "onclick",
                EventCallback.Factory.Create<MouseEventArgs>(loadMore.Receiver,
                    () => loadMore.LoadMore(more)));
            builder.AddEventStopPropagationAttribute(6, "onclick", true);
            builder.OpenComponent<RadzenIcon>(7);
            builder.AddAttribute(8, "Icon", more.Previous ? "expand_less" : "expand_more");
            builder.AddAttribute(9, "class", "zauber-icon-muted");
            builder.AddAttribute(19, "style", "color: var(--rz-primary);");
            builder.CloseComponent();
            builder.AddContent(10, loadMore.Text.ShowMoreText(more));
            builder.CloseElement();
            return;
        }

        builder.OpenComponent<RadzenIcon>(11);
        builder.AddAttribute(12, "Icon", more.Previous ? "expand_less" : "expand_more");
        builder.AddAttribute(13, "class", "zauber-icon-muted");
        builder.AddAttribute(18, "style", "color: var(--rz-primary);");
        builder.CloseComponent();
        builder.OpenElement(14, "span");
        builder.AddAttribute(15, "class", "zauber-tree-load-more");
        builder.AddAttribute(16, "style", "color: var(--rz-primary); white-space: nowrap;");
        // The admin's text when the tree gave it (the parameterless templates have none to give)
        builder.AddContent(17, text?.ShowMoreText(more) ?? string.Empty);
        builder.CloseElement();
    }

    public static RenderFragment<T> CreateContentTypeTreeTemplate<T>() where T : class
    {
        return context => builder =>
        {
            var treeItem = context as RadzenTreeItem;
            if (treeItem?.Value is ContentType content)
            {
                if (content.Icon.IsNullOrWhiteSpace())
                {
                    content.Icon = "description";
                }

                builder.OpenComponent<RadzenIcon>(0);
                builder.AddAttribute(1, "Icon", content.Icon);
                builder.AddAttribute(2, "class", "zauber-icon-muted");
                builder.CloseComponent();


                builder.OpenElement(3, "span");
                builder.AddAttribute(4, "style",
                    "display: inline-block; white-space: nowrap; overflow: hidden; text-overflow: ellipsis;");

                builder.AddContent(5, content.Name); // the text
                builder.CloseElement();
            }
        };
    }
    
    public static RenderFragment<T> CreateMediaTreeTemplate<T>() where T : class => MediaTreeTemplate<T>(null, null);

    /// <summary>
    /// As <see cref="CreateMediaTreeTemplate{T}()"/>, with a "Show more" row's text in the admin's language: for a tree
    /// that loads the row's page when the row is selected (the parameterless template shows the row without text).
    /// </summary>
    public static RenderFragment<T> CreateMediaTreeTemplate<T>(IStringLocalizer<ZauberText> text) where T : class =>
        MediaTreeTemplate<T>(null, text);

    /// <summary>
    /// As <see cref="CreateMediaTreeTemplate{T}()"/>, with the "Show more" row as a button that calls
    /// <paramref name="loadMore"/> without selecting the row (ZA-161).
    /// </summary>
    /// <param name="receiver">The tree component (it re-renders after the click).</param>
    /// <param name="loadMore">Loads the next page in the row's place.</param>
    /// <param name="text">The admin's text: the row says how many more there are in the admin's language.</param>
    public static RenderFragment<T> CreateMediaTreeTemplate<T>(object receiver, Func<TreeLoadMore, Task> loadMore,
        IStringLocalizer<ZauberText> text)
        where T : class => MediaTreeTemplate<T>(new LoadMoreHandler(receiver, loadMore, text), text);

    private static RenderFragment<T> MediaTreeTemplate<T>(LoadMoreHandler? loadMore, IStringLocalizer<ZauberText>? text)
        where T : class
    {
        return context => builder =>
        {
            var treeItem = context as RadzenTreeItem;
            if (treeItem?.Value is TreeLoadMore more)
            {
                AddLoadMore(builder, more, loadMore, text);
            }
            else if (treeItem?.Value is Media.Models.Media media)
            {
                if (media.MediaType == MediaType.Image)
                {
                    // A small copy through the site's writer of image addresses, signed when the site signs (D255,
                    // ZA-407); "??width" asked for the original (ZA-400)
                    builder.OpenComponent<ZauberCMS.Components.Shared.MediaThumbnail>(0);
                    builder.AddAttribute(1, nameof(ZauberCMS.Components.Shared.MediaThumbnail.Media), media);
                    builder.AddAttribute(2, "style", "width: 25px; height: 25px; margin-right:4px;");
                    builder.AddAttribute(3, "class", "zauber-media-thumb");
                    builder.CloseComponent();
                }
                else
                {
                    builder.OpenComponent<RadzenIcon>(0);
                    builder.AddAttribute(1, "Icon", media.MediaType.GetIcon());
                    builder.AddAttribute(2, "class", "zauber-icon-muted");
                    builder.CloseComponent();
                }

                AddText(builder, media.Name, media.Id);
            }
        };
    }
}