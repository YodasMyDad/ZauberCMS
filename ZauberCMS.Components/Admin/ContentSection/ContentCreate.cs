using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using ZauberCMS.Components.Admin.ContentSection.Dialogs;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;

namespace ZauberCMS.Components.Admin.ContentSection;

/// <summary>
/// Create content (R3.16, C08; mock-ups <c>workspace/c08-a</c>…<c>c08-c</c>; RV-29): the types a page can be here, in a
/// side panel of rows (Umbraco's create options modal, with no search), and the editor of a new page of the type chosen.
/// With one type allowed the panel is skipped and the editor opens at once; with none the panel says so. It replaces the
/// full page that listed the types (<see cref="Urls.AdminCreateContent"/> with no type, still served for an address
/// someone kept).
/// </summary>
internal static class ContentCreate
{
    /// <summary>The query parameter of the create address that names the new page's content type.</summary>
    public const string ContentTypeQuery = "contentType";

    /// <summary>The editor of a new page of <paramref name="contentTypeId"/> under <paramref name="parentId"/> (null: at
    /// the top level), as a site path.</summary>
    public static string Url(Guid? parentId, Guid contentTypeId) => parentId is { } id
        ? $"{Urls.AdminCreateContent}/{id}?{ContentTypeQuery}={contentTypeId}"
        : $"{Urls.AdminCreateContent}?{ContentTypeQuery}={contentTypeId}";

    /// <summary>
    /// Starts a new page under <paramref name="parentId"/> (null: at the top level), whose name is
    /// <paramref name="parentName"/>: the editor at once when one type is allowed there, else the Create panel.
    /// </summary>
    public static async Task StartAsync(IModalService modals, NavigationManager navigation, IContentService content,
        IStringLocalizer<ZauberText> text, Guid? parentId, string? parentName)
    {
        var types = await ContentPlaces.CreatableTypesAsync(content, parentId);
        if (types.Count == 1)
        {
            navigation.NavigateTo(navigation.ToSiteUrl(Url(parentId, types[0].Id)));
            return;
        }

        // "Create under Home", or under the section at the top level (c08-a, c08-b)
        var under = parentId == null ? text["sections_content"].Value : parentName ?? string.Empty;
        var parameters = new Dictionary<string, object>
        {
            { nameof(CreateContentPanel.ParentName), under },
            { nameof(CreateContentPanel.ContentTypes), types }
        };
        if (parentId is { } id)
        {
            parameters.Add(nameof(CreateContentPanel.ParentId), id);
        }

        await modals.OpenSidePanel<CreateContentPanel>(text["content_createUnder", under], text["content_chooseContentType"],
            "add", parameters).Result;
    }
}
