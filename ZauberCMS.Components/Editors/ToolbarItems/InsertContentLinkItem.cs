using Blazored.Modal.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using ZauberCMS.Components.Editors.Dialogs;
using ZauberCMS.Components.Editors.Dialogs.Models;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.RTE.Models;

namespace ZauberCMS.Components.Editors.ToolbarItems;

/// <summary>
/// Toolbar item for inserting links to content or external URLs
/// </summary>
[method: ActivatorUtilitiesConstructor]
public class InsertContentLinkItem(IModalService modalService, IStringLocalizer<ZauberText> text) : ToolbarItemBase
{
    /// <summary>Made by hand rather than by the editor: its text is ZauberCMS's English.</summary>
    public InsertContentLinkItem(IModalService modalService) : this(modalService, EditorText.English)
    {
    }

    public override string Id => "insertContentLink";
    public override string Label => text["editors_insertLink"];
    public override string Tooltip => text["editors_insertLink"];
    public override string IconSvg =>
        "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M10 13a5 5 0 0 0 7.07 0l3-3a5 5 0 0 0-7.07-7.07l-1.5 1.5\"/><path d=\"M14 11a5 5 0 0 0-7.07 0l-3 3a5 5 0 0 0 7.07 7.07l1.5-1.5\"/></svg>";
    public override string Shortcut => "Control+k";
    public override bool IsToggle => true;
    public override IReadOnlyList<string> TrackedTags => ["a"];
    public override string PrimaryTag => "a";

    public override async Task ExecuteAsync(IEditorApi api, CancellationToken cancellationToken)
    {
        var selection = await api.GetSelectionAsync(cancellationToken);
        var existingLink = await api.GetLinkAtCursorAsync(cancellationToken);

        // Only open if there's selected text or cursor is on a link
        if ((selection != null && !string.IsNullOrWhiteSpace(selection.Text)) || existingLink != null)
        {
            if (existingLink != null)
            {
                // Select the whole existing link while the editor still has focus, so the saved selection
                // covers it and the new <a> replaces the old one instead of nesting inside it.
                await api.SelectLinkAtCursorAsync(cancellationToken);
            }

            await api.SaveSelectionAsync(cancellationToken);

            var parameters = new Dictionary<string, object>();
            
            if (selection != null)
            {
                parameters.Add(nameof(ContentLinkDialog.CurrentSelection), selection);
            }
            
            if (existingLink != null)
            {
                parameters.Add(nameof(ContentLinkDialog.ExistingLink), existingLink);

                // LinkInfo has no data attributes, so find the content the link points at in the editor HTML;
                // without it, saving the link from the Manual tab would drop data-contentid (ZA-135)
                var existingContentId = FindContentId(await api.GetHtmlAsync(cancellationToken), existingLink.Href);
                if (existingContentId != null)
                {
                    parameters.Add(nameof(ContentLinkDialog.ExistingContentId), existingContentId.Value);
                }
            }

            var modal = modalService.OpenSidePanel<ContentLinkDialog>(text["editors_insertLink"], subtitle: null, icon: "link", parameters);
            var result = await modal.Result;

            if (result.Confirmed && result.Data != null)
            {
                await api.RestoreSelectionAsync(cancellationToken);

                // Handle the result based on type
                if (result.Data is ContentLinkResult contentLinkResult)
                {
                    await InsertContentLink(api, contentLinkResult.Content, contentLinkResult.LinkText, contentLinkResult.Url);
                }
                else if (result.Data is ManualLinkResult manualLinkResult)
                {
                    await InsertManualLink(api, manualLinkResult.Url, manualLinkResult.Text, 
                        manualLinkResult.Title, manualLinkResult.Target, manualLinkResult.Rel, manualLinkResult.ContentId);
                }

                await api.ClearSavedSelectionAsync(cancellationToken);
            }
            else
            {
                // RTE 3.x: closing a panel no longer clears the saved selection for us
                await api.ClearSavedSelectionAsync(cancellationToken);
            }
        }
    }

    /// <summary>
    /// The <c>data-contentid</c> of a link in <paramref name="html"/> whose href is <paramref name="href"/>, if any.
    /// Links with the same href point at the same content, so the first match is enough.
    /// </summary>
    public static Guid? FindContentId(string? html, string? href)
    {
        if (string.IsNullOrWhiteSpace(html) || string.IsNullOrWhiteSpace(href))
        {
            return null;
        }

        var doc = new HtmlAgilityPack.HtmlDocument();
        doc.LoadHtml(html);
        var links = doc.DocumentNode.SelectNodes("//a[@data-contentid]");
        if (links == null)
        {
            return null;
        }

        foreach (var link in links)
        {
            var linkHref = System.Net.WebUtility.HtmlDecode(link.GetAttributeValue("href", string.Empty));
            if (string.Equals(linkHref.Trim(), href.Trim(), StringComparison.Ordinal) &&
                Guid.TryParse(link.GetAttributeValue("data-contentid", string.Empty), out var contentId))
            {
                return contentId;
            }
        }

        return null;
    }

    private static async Task InsertContentLink(IEditorApi api, Content content, string linkText, string url) =>
        await api.InsertHtmlAsync(ContentLinkHtml(content, linkText, url));

    private static async Task InsertManualLink(IEditorApi api, string url, string text, string? title, string? target, string? rel, Guid? contentId = null) =>
        await api.InsertHtmlAsync(ManualLinkHtml(url, text, title, target, rel, contentId));

    /// <summary>
    /// A link to a page, as the link panel's Content tab gives it; also the Radzen editor's link tool's (ZA-531), which
    /// gives <paramref name="innerHtml"/> for a linked image: the link holds it in place of the text.
    /// </summary>
    internal static string ContentLinkHtml(Content content, string linkText, string url, string? innerHtml = null)
    {
        var attributes = new List<string>
        {
            $"href=\"{System.Web.HttpUtility.HtmlAttributeEncode(url)}\"",
            $"data-contentid=\"{content.Id}\""
        };

        return $"<a {string.Join(" ", attributes)}>{innerHtml ?? System.Web.HttpUtility.HtmlEncode(linkText)}</a>";
    }

    /// <summary>
    /// A link to an address, as the link panel's Manual tab gives it; also the Radzen editor's link tool's (ZA-531),
    /// which gives <paramref name="innerHtml"/> for a linked image: the link holds it in place of the text.
    /// </summary>
    internal static string ManualLinkHtml(string url, string text, string? title, string? target, string? rel,
        Guid? contentId = null, string? innerHtml = null)
    {
        var attrs = new Dictionary<string, string>
        {
            ["href"] = url
        };

        if (!string.IsNullOrWhiteSpace(target))
        {
            attrs["target"] = target;
        }

        if (!string.IsNullOrWhiteSpace(rel))
        {
            attrs["rel"] = rel;
        }

        if (!string.IsNullOrWhiteSpace(title))
        {
            attrs["title"] = title;
        }
        
        // Add data-contentid if link originated from content selection
        if (contentId.HasValue)
        {
            attrs["data-contentid"] = contentId.Value.ToString();
        }

        // Build the link HTML
        var attrString = string.Join(" ", attrs.Select(kvp => $"{kvp.Key}=\"{System.Web.HttpUtility.HtmlAttributeEncode(kvp.Value)}\""));
        return $"<a {attrString}>{innerHtml ?? System.Web.HttpUtility.HtmlEncode(text)}</a>";
    }
}

