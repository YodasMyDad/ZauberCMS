namespace ZauberCMS.Core.Content.Interfaces;

/// <summary>
/// A block view (<see cref="IContentBlockView"/>) or admin preview (<see cref="IContentBlockPreview"/>) that shows its
/// block's settings (UI redesign R4.10e, Lee's B2): implement it, with <c>[Parameter]</c> on <see cref="Settings"/>, and
/// <c>RenderBlock</c> on the site and the Block List editor's preview set the block's settings row there. Opt-in: a
/// view that does not implement it is given no <c>Settings</c> parameter, so views made before block settings keep
/// working (a component is refused a parameter it does not declare).
/// </summary>
public interface IContentBlockSettings
{
    /// <summary>
    /// The block's settings row (an element of the settings type its list gives the block's type), or null when the
    /// block has none. On the site it holds the published values; in the admin's preview, what the editor hands
    /// <c>BlockPreview</c>.
    /// </summary>
    Models.Content? Settings { get; set; }
}
