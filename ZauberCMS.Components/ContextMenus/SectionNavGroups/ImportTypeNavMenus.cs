using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Admin.StructureSection.Dialogs;
using ZauberCMS.Core;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Sections.Interfaces;

namespace ZauberCMS.Components.ContextMenus.SectionNavGroups;

/// <summary>
/// "Import…" on a Structure caption's "…" (UI redesign R5.18, mock-ups <c>types/t36-b</c>, <c>shell/b03-a</c>; RV-39,
/// Umbraco's document type Import entity action): after a separator, not on "+", as it is not a Create action. It
/// opens the import panel (<see cref="ImportContentType"/>), which takes a file made by a type's Export; the type goes
/// into the tree its file says, whichever caption it was opened from.
/// </summary>
public abstract class ImportTypeNavMenu(IStringLocalizer<ZauberText> text) : ISectionNavGroupAction
{
    public string Text => text["contextMenus_import"];
    public string Icon => "upload_file";
    public string IconColor => string.Empty;
    public abstract string SectionNavGroupAlias { get; }
    public int SortOrder => 100;

    /// <summary>The menu part it is in: after the Create items' separator (Roadmap R2.6, RV-39).</summary>
    public ContextMenuGroup Group => ContextMenuGroup.General;

    /// <summary>The caption's name, the panel's sub line ("Content types").</summary>
    protected abstract string GroupName { get; }

    public Task ContextMenuAction(MenuItemEventArgs e, NavigationManager navigationManager, ContextMenuService contextMenuService,
        IModalService modalService)
    {
        contextMenuService.Close();
        modalService.OpenSidePanel<ImportContentType>(text["structure_importTitle"], GroupName, "upload_file");
        return Task.CompletedTask;
    }

    /// <summary>The localiser, for a caption's name.</summary>
    protected IStringLocalizer<ZauberText> Localizer => text;
}

/// <summary>Import… on the Content types caption (R5.18).</summary>
public class ImportContentTypeNavMenu(IStringLocalizer<ZauberText> text) : ImportTypeNavMenu(text)
{
    public override string SectionNavGroupAlias => Constants.Sections.SectionNavGroups.StructureContentTypesNavGroup;
    protected override string GroupName => Localizer["trees_contentTypes"];
}

/// <summary>Import… on the Element types caption (R5.18).</summary>
public class ImportElementTypeNavMenu(IStringLocalizer<ZauberText> text) : ImportTypeNavMenu(text)
{
    public override string SectionNavGroupAlias => Constants.Sections.SectionNavGroups.StructureElementTypesNavGroup;
    protected override string GroupName => Localizer["trees_elementTypes"];
}

/// <summary>Import… on the Compositions caption (R5.18).</summary>
public class ImportCompositionNavMenu(IStringLocalizer<ZauberText> text) : ImportTypeNavMenu(text)
{
    public override string SectionNavGroupAlias => Constants.Sections.SectionNavGroups.StructureCompositionsNavGroup;
    protected override string GroupName => Localizer["trees_compositions"];
}
