namespace Blazored.Modal;

public class ModalOptions
{
    public ModalPosition? Position { get; set; }
    public string? PositionCustomClass { get; set; }
    public ModalSize? Size { get; set; }
    public string? SizeCustomClass { get; set; }
    public string? OverlayCustomClass { get; set; }
    public string? Class { get; set; }
    public bool? DisableBackgroundCancel { get; set; }
    public bool? HideHeader { get; set; }
    public bool? HideCloseButton { get; set; }
    public ModalAnimationType? AnimationType { get; set; }
    public bool? UseCustomLayout { get; set; }
    public bool? ActivateFocusTrap { get; set; }

    /// <summary>
    /// ZauberCMS (UI redesign R3.1): a side panel's sub line under its title, one line saying what the panel is for
    /// ("For Featured articles", the item it moves). Shown only by the side-panel shell
    /// (<c>DialogExtensions.OpenSidePanel</c>); a centred modal shows none.
    /// </summary>
    public string? Subtitle { get; set; }

    /// <summary>
    /// ZauberCMS (UI redesign R3.1): a side panel's icon, a Material Symbols name ("drive_file_move") drawn in a tile
    /// before its title. Shown only by the side-panel shell; a centred modal shows none.
    /// </summary>
    public string? Icon { get; set; }
}
