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

    /// <summary>As the template above, with the amber dot of unsaved changes on the page <paramref name="unsaved"/>
    /// says is open in an editor with changes not saved (guide §7.2 state 8, Roadmap R2.8).</summary>
    internal static RenderFragment<T> CreateContentTreeTemplate<T>(object receiver, Func<TreeLoadMore, Task> loadMore,
        IStringLocalizer<ZauberText> text, Func<Guid, bool> unsaved)
        where T : class => ContentTreeTemplate<T>(new LoadMoreHandler(receiver, loadMore, text), text, unsaved);

    /// <summary>As the template above, a picker's (R3.16, R3.19, RV-29; mock-ups editors/e04-c, e04-d; Umbraco's tree
    /// picker disables what its <c>pickableFilter</c> refuses): a page <paramref name="selectable"/> refuses is greyed
    /// out, said as ", can't be chosen", and marked <see cref="TreeItemOffAttribute"/>, which the tree's script turns
    /// into <c>aria-disabled</c> on its row (its caret still opens it); a page <paramref name="chosen"/> says is chosen
    /// has a tick at the row's end, said as ", chosen".</summary>
    internal static RenderFragment<T> CreateContentTreeTemplate<T>(object receiver, Func<TreeLoadMore, Task> loadMore,
        IStringLocalizer<ZauberText> text, Func<Guid, bool> unsaved, Func<Content.Models.Content, bool>? selectable,
        Func<Content.Models.Content, bool>? chosen)
        where T : class => ContentTreeTemplate<T>(new LoadMoreHandler(receiver, loadMore, text), text, unsaved, selectable,
            chosen);

    /// <summary>
    /// The attribute that marks a node a picker can't choose (<c>ContentTree.Selectable</c>): its row is given
    /// <c>aria-disabled="true"</c> by the tree's script and drawn greyed out (zauber-components.css).
    /// </summary>
    public const string TreeItemOffAttribute = "data-zauber-tree-off";

    private static RenderFragment<T> ContentTreeTemplate<T>(LoadMoreHandler? loadMore, IStringLocalizer<ZauberText>? text,
        Func<Guid, bool>? unsaved = null, Func<Content.Models.Content, bool>? selectable = null,
        Func<Content.Models.Content, bool>? chosen = null)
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
                // Not published as stored (never published, a saved draft over it, or in the recycle bin): the name is
                // italic in the secondary text colour, a saved draft too (guide §7.2 state 9; the dot is for unsaved
                // edits only, R2.8)
                var pending = content.Deleted || hasDraft || !content.Published;

                if (!string.IsNullOrWhiteSpace(content.ContentType?.Icon))
                {
                    builder.OpenComponent<RadzenIcon>(0);
                    builder.AddAttribute(1, "Icon", content.ContentType.Icon);
                    builder.AddAttribute(2, "class", "zauber-icon-muted");
                    builder.CloseComponent();
                }

                // In a picker, a page that can't be chosen is greyed out (R3.16, R3.19)
                var off = selectable != null && !selectable(content);
                builder.OpenElement(3, "span");
                // One line, cut with an ellipsis; the whole name in its tooltip (zauber-tree-name)
                builder.AddAttribute(4, "class", pending ? "zauber-tree-name zauber-tree-pending" : "zauber-tree-name");
                builder.AddAttribute(5, "title", content.Name);
                // The tree scrolls to the page shown by it (ZA-417)
                builder.AddAttribute(6, TreeItemAttribute, content.Id.ToString("D"));
                if (off)
                {
                    // A place a picker can't choose: its row is aria-disabled, set by the tree's script from this mark
                    builder.AddAttribute(7, TreeItemOffAttribute, "true");
                }

                builder.AddContent(8, content.Name); // the text
                // The state in words too, for a screen reader (the italics are seen only, ZA-439): a page in the
                // recycle bin is in the bin's own tree
                if (text != null && !content.Deleted && (hasDraft || !content.Published))
                {
                    builder.OpenElement(9, "span");
                    builder.AddAttribute(10, "class", "rz-sr-only");
                    builder.AddContent(11, content.Published
                        ? text["trees_pageHasUnpublishedChanges"].Value
                        : text["trees_pageUnpublished"].Value);
                    builder.CloseElement();
                }

                // And said in words, as a picker's search results say it (R3.19)
                if (text != null && off)
                {
                    builder.OpenElement(12, "span");
                    builder.AddAttribute(13, "class", "rz-sr-only");
                    builder.AddContent(14, text["editors_pickerCannotChoose"].Value);
                    builder.CloseElement();
                }

                builder.CloseElement();

                // In a picker, a chosen page: a tick at the row's end, said as ", chosen" (mock-up editors/e04-c)
                if (chosen != null && chosen(content))
                {
                    builder.OpenElement(50, "span");
                    builder.AddAttribute(51, "class", "zauber-tree-chosen");
                    builder.OpenComponent<RadzenIcon>(52);
                    builder.AddAttribute(53, "Icon", "check");
                    builder.AddAttribute(57, "aria-hidden", "true");
                    builder.CloseComponent();
                    if (text != null)
                    {
                        builder.OpenElement(54, "span");
                        builder.AddAttribute(55, "class", "rz-sr-only");
                        builder.AddContent(56, text["editors_pickerChosenItem"].Value);
                        builder.CloseElement();
                    }

                    builder.CloseElement();
                }

                // A page with public access set: a lock at the row's end, said as ", protected" (guide §7.2 state 11)
                if (content.ContentRoles.Count != 0)
                {
                    builder.OpenElement(30, "span");
                    builder.AddAttribute(31, "class", "zauber-tree-state");
                    builder.OpenComponent<RadzenIcon>(32);
                    builder.AddAttribute(33, "Icon", "lock");
                    builder.CloseComponent();
                    if (text != null)
                    {
                        builder.OpenElement(34, "span");
                        builder.AddAttribute(35, "class", "rz-sr-only");
                        builder.AddContent(36, text["trees_protected"].Value);
                        builder.CloseElement();
                    }

                    builder.CloseElement();
                }

                // The page open in the editor with changes not saved: an amber dot, said as ", unsaved changes"
                if (unsaved != null && text != null && unsaved(content.Id))
                {
                    builder.OpenElement(40, "span");
                    builder.AddAttribute(41, "class", "zauber-tree-unsaved");
                    builder.OpenElement(42, "span");
                    builder.AddAttribute(43, "class", "rz-sr-only");
                    builder.AddContent(44, text["trees_unsavedChanges"].Value);
                    builder.CloseElement();
                    builder.CloseElement();
                }
            }
        };
    }

    /// <summary>A node's text in a span of its own: the tree item's accessible name is read from it. With an item's id,
    /// the span marks the node with it (<see cref="TreeItemAttribute"/>).</summary>
    private static void AddText(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder, string? text,
        Guid? itemId = null)
    {
        builder.OpenElement(20, "span");
        // One line, cut with an ellipsis; the whole name in its tooltip (zauber-tree-name, R2.5)
        builder.AddAttribute(21, "class", "zauber-tree-name");
        builder.AddAttribute(22, "title", text);
        if (itemId != null)
        {
            builder.AddAttribute(23, TreeItemAttribute, itemId.Value.ToString("D"));
        }

        builder.AddContent(24, text);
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
        // Text only, aligned with the names above it, and it wraps when long (zauber-tree-load-more; R2.5, b05-a)
        if (loadMore != null)
        {
            builder.OpenElement(0, "button");
            builder.AddAttribute(1, "type", "button");
            // Not a Tab stop inside the tree: the arrow keys reach the row and Enter selects it, which loads too
            builder.AddAttribute(2, "tabindex", "-1");
            builder.AddAttribute(3, "class", "zauber-tree-load-more");
            builder.AddAttribute(5, "onclick",
                EventCallback.Factory.Create<MouseEventArgs>(loadMore.Receiver,
                    () => loadMore.LoadMore(more)));
            builder.AddEventStopPropagationAttribute(6, "onclick", true);
            builder.AddContent(10, loadMore.Text.ShowMoreText(more));
            builder.CloseElement();
            return;
        }

        builder.OpenElement(14, "span");
        builder.AddAttribute(15, "class", "zauber-tree-load-more");
        // The admin's text when the tree gave it (the parameterless templates have none to give)
        builder.AddContent(17, text?.ShowMoreText(more) ?? string.Empty);
        builder.CloseElement();
    }

    public static RenderFragment<T> CreateContentTypeTreeTemplate<T>() where T : class =>
        ContentTypeTreeTemplate<T>(null, null, null, foldersChoosable: false);

    /// <summary>
    /// As <see cref="CreateContentTypeTreeTemplate{T}()"/>, for a picker of folders (the Move panel's, R5.16): a folder or
    /// type <paramref name="selectable"/> refuses is greyed out (<see cref="TreeItemOffAttribute"/>) and said as
    /// ", can't be chosen" in the admin's language.
    /// </summary>
    internal static RenderFragment<T> CreateContentTypeTreeTemplate<T>(Func<ContentType, bool>? selectable,
        IStringLocalizer<ZauberText>? text) where T : class =>
        ContentTypeTreeTemplate<T>(text, selectable, null, foldersChoosable: true);

    /// <summary>
    /// As <see cref="CreateContentTypeTreeTemplate{T}()"/>, a picker's (the Block List settings' element-type picker,
    /// UI redesign R4.10c, <c>editor-settings/f10-b-2</c>; as the content picker's tree, R3.19): a type
    /// <paramref name="selectable"/> refuses is greyed out, said as ", can't be chosen" and marked
    /// <see cref="TreeItemOffAttribute"/> (its row is <c>aria-disabled</c>); a type <paramref name="chosen"/> says is
    /// chosen has a tick at the row's end, said as ", chosen". A folder is never greyed out: it opens.
    /// </summary>
    internal static RenderFragment<T> CreateContentTypeTreeTemplate<T>(IStringLocalizer<ZauberText> text,
        Func<ContentType, bool>? selectable, Func<ContentType, bool>? chosen) where T : class =>
        ContentTypeTreeTemplate<T>(text, selectable, chosen, foldersChoosable: false);

    // foldersChoosable: whether a folder can be greyed out (a picker of folders) or always opens (a picker of types)
    private static RenderFragment<T> ContentTypeTreeTemplate<T>(IStringLocalizer<ZauberText>? text,
        Func<ContentType, bool>? selectable, Func<ContentType, bool>? chosen, bool foldersChoosable) where T : class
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

                var off = selectable != null && (foldersChoosable || !content.IsFolder) && !selectable(content);
                builder.OpenElement(3, "span");
                // One line, cut with an ellipsis; the whole name in its tooltip (R2.5)
                builder.AddAttribute(4, "class", "zauber-tree-name");
                builder.AddAttribute(5, "title", content.Name);
                if (off)
                {
                    // A place or type the picker can't choose: its row is aria-disabled, set by the tree's script from this mark
                    builder.AddAttribute(6, TreeItemOffAttribute, "true");
                }

                builder.AddContent(7, content.Name); // the text
                if (text != null && off)
                {
                    builder.OpenElement(8, "span");
                    builder.AddAttribute(9, "class", "rz-sr-only");
                    builder.AddContent(10, text["editors_pickerCannotChoose"].Value);
                    builder.CloseElement();
                }

                builder.CloseElement();

                if (chosen != null && !content.IsFolder && chosen(content))
                {
                    builder.OpenElement(11, "span");
                    builder.AddAttribute(12, "class", "zauber-tree-chosen");
                    builder.OpenComponent<RadzenIcon>(13);
                    builder.AddAttribute(14, "Icon", "check");
                    builder.AddAttribute(15, "aria-hidden", "true");
                    builder.CloseComponent();
                    if (text != null)
                    {
                        builder.OpenElement(16, "span");
                        builder.AddAttribute(17, "class", "rz-sr-only");
                        builder.AddContent(18, text["editors_pickerChosenItem"].Value);
                        builder.CloseElement();
                    }

                    builder.CloseElement();
                }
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

    // As above; with thumbnails false an image's row shows its type's icon, as a file's (MediaTree.Thumbnails: the
    // picker's tree, e05-i, RV-281)
    internal static RenderFragment<T> CreateMediaTreeTemplate<T>(object receiver, Func<TreeLoadMore, Task> loadMore,
        IStringLocalizer<ZauberText> text, bool thumbnails)
        where T : class => MediaTreeTemplate<T>(new LoadMoreHandler(receiver, loadMore, text), text, thumbnails);

    // As above; an item <paramref name="selectable"/> refuses is greyed out, as a content picker's (MediaTree.Selectable:
    // the move panel, R6.4)
    internal static RenderFragment<T> CreateMediaTreeTemplate<T>(object receiver, Func<TreeLoadMore, Task> loadMore,
        IStringLocalizer<ZauberText> text, bool thumbnails, Func<Media.Models.Media, bool>? selectable)
        where T : class => MediaTreeTemplate<T>(new LoadMoreHandler(receiver, loadMore, text), text, thumbnails, selectable);

    private static RenderFragment<T> MediaTreeTemplate<T>(LoadMoreHandler? loadMore, IStringLocalizer<ZauberText>? text,
        bool thumbnails = true, Func<Media.Models.Media, bool>? selectable = null)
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
                if (thumbnails && media.MediaType == MediaType.Image)
                {
                    // A small copy through the site's writer of image addresses, signed when the site signs (D255,
                    // ZA-407); "??width" asked for the original (ZA-400)
                    builder.OpenComponent<ZauberCMS.Components.Shared.MediaThumbnail>(0);
                    builder.AddAttribute(1, nameof(ZauberCMS.Components.Shared.MediaThumbnail.Media), media);
                    builder.AddAttribute(3, "class", "zauber-media-thumb zauber-tree-thumb");
                    builder.CloseComponent();
                }
                else
                {
                    builder.OpenComponent<RadzenIcon>(0);
                    builder.AddAttribute(1, "Icon", media.MediaType.GetIcon());
                    builder.AddAttribute(2, "class", "zauber-icon-muted");
                    builder.CloseComponent();
                }

                if (selectable != null && !selectable(media))
                {
                    // A place the picker can't choose: greyed out, its row aria-disabled by the tree's script from this
                    // mark, and said in words (as the content tree's, R3.16)
                    builder.OpenElement(10, "span");
                    builder.AddAttribute(11, "class", "zauber-tree-name");
                    builder.AddAttribute(12, "title", media.Name);
                    builder.AddAttribute(13, TreeItemAttribute, media.Id.ToString("D"));
                    builder.AddAttribute(14, TreeItemOffAttribute, "true");
                    builder.AddContent(15, media.Name);
                    if (text != null)
                    {
                        builder.OpenElement(16, "span");
                        builder.AddAttribute(17, "class", "rz-sr-only");
                        builder.AddContent(18, text["editors_pickerCannotChoose"].Value);
                        builder.CloseElement();
                    }

                    builder.CloseElement();
                    return;
                }

                AddText(builder, media.Name, media.Id);
            }
        };
    }
}