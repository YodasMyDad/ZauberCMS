using ZauberCMS.Core.Media.Models;

namespace ZauberCMS.Components.Editors.Models;

/// <summary>
/// The Media Picker's settings: how many items, which kinds, and (from <see cref="MediaPickerCropSettings"/>, Roadmap
/// D253) the crops of each picked image and whether a pick can have its own focal point.
/// </summary>
public class MediaPickerSettings : MediaPickerCropSettings
{
    public int? MaxAllowed { get; set; }
    public IEnumerable<MediaType>? AllowedMediaTypes { get; set; }
}
