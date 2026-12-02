using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Admin.StructureSection.Dialogs;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Shared;

namespace ZauberCMS.Components.ContextMenus.Structure;

/// <summary>
/// Deletes a content type, element type, composition or folder from the Structure trees and the type's page Actions
/// (ZP-280, Roadmap D473; Umbraco's document type entity actions include Delete). What holds it back is read first and
/// said before any red confirm, with Close only (UI redesign R5.13, R5.16; mock-ups <c>types/t11-a</c>,
/// <c>t32-a</c>…<c>t32-d</c>; RV-39): a type's pages (those in the recycle bin counted), an element type's pages with
/// how each holds its blocks, a composition's types, a folder's contents. Only an item nothing holds back gets the red
/// confirm (<c>t11-b</c>); the service still refuses, and says why, what changed meanwhile. The type's open pages leave
/// for its folder, else the section (D223).
/// </summary>
public class DeleteContentTypeContextMenu(IContentService contentService, IBackOfficeAccessService backOfficeAccess,
    AuthenticationStateProvider authenticationStateProvider, DialogService confirmService,
    NotificationService notificationService, AppState appState, IStringLocalizer<ZauberText> text) : ITreeContextMenu
{
    public List<string> Sections { get; } = [];

    public List<string> TreeAlias { get; } =
    [
        Constants.Sections.Trees.StructureContentTypeTree, Constants.Sections.Trees.StructureElementTypeTree,
        Constants.Sections.Trees.StructureCompositionsTree
    ];

    public string Text(TreeItemContextMenuEventArgs args) => text["general_delete"];

    public string Icon(TreeItemContextMenuEventArgs args) => "delete";

    public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;

    public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) => args.Value is ContentType;

    public async Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e,
        NavigationManager navigationManager, ContextMenuService contextMenuService, IModalService modalService)
    {
        contextMenuService.Close();
        if (args.Value is not ContentType type)
        {
            return;
        }

        // The caller checks access, not the service (Roadmap D27): a plugin page may show the Structure trees' items
        var user = (await authenticationStateProvider.GetAuthenticationStateAsync()).User;
        var name = type.Name ?? string.Empty;
        if (!await backOfficeAccess.CanOpenSectionAsync(user, Constants.Sections.StructureSection))
        {
            // What did not happen to what, the reason as its text (UI guide §6.7, ZA-781)
            notificationService.ToastError(text["contextMenus_itemNotDeleted", name], text["structure_cannotDeleteContentType"]);
            return;
        }

        // What holds it back, said before any red confirm (t32-a…t32-d, t11-a)
        if (await RefusalAsync(type, name) is { } refusal)
        {
            await confirmService.ConfirmAsync(refusal);
            return;
        }

        var confirmed = await confirmService.ConfirmAsync(new AdminConfirmOptions
        {
            Title = text["structure_deleteTypeTitle", name],
            Text = type.IsFolder
                ? text["structure_deleteFolderConfirm", name]
                : text["structure_deleteContentTypeNamedConfirm", name],
            // A composition no type uses says so (t11-b, B8)
            Body = type.IsComposition ? Paragraph(text["structure_compositionUnused"]) : null,
            ConfirmText = text["general_delete"],
            Danger = true,
            Icon = "delete_forever"
        });
        if (!confirmed)
        {
            return;
        }

        var result = await contentService.DeleteContentTypeAsync(new DeleteContentTypeParameters { ContentTypeId = type.Id });
        if (!result.Success)
        {
            // What changed since it was read (a page made, a type given the composition): the service's own reason
            notificationService.ToastMessages(result.Messages, text);
            return;
        }

        notificationService.ToastSuccess(text["contextMenus_itemDeleted", name]);
        // The trees reload and the type's open pages leave (ContentTypeEditor, D223)
        await appState.NotifyContentTypeDeleted(type, user.Identity?.Name ?? string.Empty);
    }

    /// <summary>
    /// What holds <paramref name="type"/> back from a delete, as a short alert (<see cref="AdminConfirmOptions.Alert"/>:
    /// Close only) says it; null when nothing does.
    /// </summary>
    private async Task<AdminConfirmOptions?> RefusalAsync(ContentType type, string name)
    {
        var title = text["structure_deleteRefusedTitle", name].Value;
        if (type.IsFolder)
        {
            // Every kind in it: a folder of any tree can hold folders too (ZA-622)
            var children = await contentService.QueryContentTypesAsync(new QueryContentTypesParameters
            {
                ParentId = type.Id, IncludeFolders = true, IncludeElementTypes = true, IncludeCompositions = true,
                OrderBy = GetContentTypesOrderBy.Name, AmountPerPage = int.MaxValue
            });
            return children.Items.Any()
                ? Alert(title, "folder", EmphasisedText.Format(text["structure_folderNotEmpty"], name), null,
                    children.Items.ToList(), text["structure_typesInFolder", name])
                : null;
        }

        if (type.IsComposition)
        {
            var usedBy = await contentService.QueryContentTypesAsync(new QueryContentTypesParameters
            {
                UsingCompositionId = type.Id, AmountPerPage = int.MaxValue
            });
            var types = usedBy.Items.ToList();
            return types.Count > 0
                ? Alert(title, "link", Bold(text.Plural("structure_compositionInUse", types.Count, "{1}").Value, name), null,
                    types, text["structure_typesUsingIt", name])
                : null;
        }

        var withUsage = (await contentService.QueryContentTypesAsync(new QueryContentTypesParameters
        {
            Ids = [type.Id], IncludeElementTypes = true, IncludeUsage = true, AmountPerPage = 1
        })).Items.FirstOrDefault();
        var usage = withUsage?.Usage;
        if (usage == null)
        {
            return null;
        }

        if (type.IsElementType)
        {
            if (usage.BlockPages.Count == 0)
            {
                return null;
            }

            var icons = (await contentService.QueryContentTypesAsync(new QueryContentTypesParameters
                {
                    Ids = usage.BlockPages.Select(p => p.ContentTypeId).Distinct().ToList(),
                    AmountPerPage = int.MaxValue
                })).Items
                .ToDictionary(t => t.Id, t => string.IsNullOrWhiteSpace(t.Icon) ? "description" : t.Icon!);
            return new AdminConfirmOptions
            {
                Title = title,
                ConfirmText = text["general_close"],
                Alert = true,
                Icon = "link",
                IconTone = AdminConfirmTone.Info,
                Body = Body(Bold(text.Plural("structure_elementTypeInUse", usage.BlockPages.Count, "{1}").Value, name),
                    null, null, usage.BlockPages, icons, text["structure_pagesWithBlocks", name])
            };
        }

        if (usage.Pages == 0)
        {
            return null;
        }

        // Its pages, and how many of them are in the recycle bin (t32-a)
        var recycled = usage.RecycledPages == 0
            ? null
            : usage.RecycledPages == usage.Pages
                ? text.Plural("structure_typeInUseAllRecycled", usage.Pages).Value
                : text.Plural("structure_typeInUseRecycled", usage.RecycledPages).Value;
        RenderFragment lede = builder =>
        {
            builder.AddContent(0, Bold(text.Plural("structure_typeInUsePages", usage.Pages, "{1}").Value, name));
            if (recycled != null)
            {
                builder.AddContent(1, " " + recycled);
            }
        };
        return Alert(title, "link", lede, text.Plural("structure_typeInUseHelp", usage.Pages, name).Value, null, null);
    }

    // A refusal: what is so as its title, why and what uses it, and Close only, the information lead (t32-a, RV-39)
    private AdminConfirmOptions Alert(string title, string icon, RenderFragment lede, string? help,
        IReadOnlyList<ContentType>? types, string? listLabel) => new()
    {
        Title = title,
        ConfirmText = text["general_close"],
        Alert = true,
        Icon = icon,
        IconTone = AdminConfirmTone.Info,
        Body = Body(lede, help, types, null, null, listLabel)
    };

    private static RenderFragment Body(RenderFragment lede, string? help, IReadOnlyList<ContentType>? types,
        IReadOnlyList<ContentTypeUsagePage>? pages, IReadOnlyDictionary<Guid, string>? pageIcons, string? listLabel) =>
        builder =>
        {
            builder.OpenComponent<ContentTypeDeleteRefusal>(0);
            builder.AddComponentParameter(1, nameof(ContentTypeDeleteRefusal.Lede), lede);
            builder.AddComponentParameter(2, nameof(ContentTypeDeleteRefusal.Help), help);
            builder.AddComponentParameter(3, nameof(ContentTypeDeleteRefusal.Types), types);
            builder.AddComponentParameter(4, nameof(ContentTypeDeleteRefusal.Pages), pages);
            builder.AddComponentParameter(5, nameof(ContentTypeDeleteRefusal.PageIcons), pageIcons);
            builder.AddComponentParameter(6, nameof(ContentTypeDeleteRefusal.ListLabel), listLabel);
            builder.CloseComponent();
        };

    // A sentence chosen by its count, its {1} kept as written ("{1}"), with the name in bold there
    private static RenderFragment Bold(string sentence, string name) => EmphasisedText.Format(sentence, string.Empty, name);

    private static RenderFragment Paragraph(string line) => builder =>
    {
        builder.OpenElement(0, "p");
        builder.AddAttribute(1, "class", "zauber-dlg-note");
        builder.AddContent(2, line);
        builder.CloseElement();
    };

    public int SortOrder => 150;

    /// <summary>The menu part it is in (Roadmap R2.6).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.Destructive;
}
