using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;

namespace ZauberCMS.Core.Content.Interfaces;

public interface IContentProperty
{
    string Name { get; }
    string Alias { get; }
    string Description { get;}
    string Icon { get; }
    public Type? SettingsComponent { get; set; }

    string? Value { get; set; }
    EventCallback<string> ValueChanged { get; set; }
    string? Settings { get; set; }
    Models.Content? Content { get; set; }
    IModalService? ModalService { get; set; }
    List<string> Scripts { get; set; }
    List<string> Styles { get; set; }
    public bool FullWidth { get; set; }

    /// <summary>
    /// True when the value cannot be changed now (a page in the recycle bin; Roadmap D460, as Umbraco's property
    /// editor UIs take <c>readonly</c>): the editor shows its value so it can be read, scrolled and copied, and offers
    /// nothing that changes it (boxes read-only, no add, remove or drag, a rich text area not editable; a list of
    /// items opens them to read). An editor honours it by declaring it as a parameter,
    /// <c>[Parameter] public bool ReadOnly { get; set; }</c>: <c>DynamicContentProperty</c> passes it only to an editor
    /// that does, so an editor written before it keeps working. On a page that leaves <c>ReadOnlyFields</c> enabled
    /// so a read-only text box can be copied (Roadmap D491), the host puts an editor that declares no
    /// <c>ReadOnly</c> in its own disabled fieldset, and drops <c>ValueChanged</c> either way
    /// (Docs/Editors.md "Editor contract").
    /// </summary>
    bool ReadOnly => false;

    /// <summary>
    /// The group the type editor's editor picker lists the editor under (UI redesign R5.14, Lee's B10; Umbraco's
    /// property editor UIs have a <c>group</c>): one of the built-in groups, <c>Common</c>, <c>Lists</c>,
    /// <c>Media</c>, <c>Pickers</c>, <c>RichContent</c> or <c>Structure</c>, shown in the admin's language, or a
    /// group of the editor's own, shown as written. An editor that does not say is in Common, so an editor written
    /// before it keeps working (Docs/Editors.md "Editor contract").
    /// </summary>
    string Category => "Common";
}
