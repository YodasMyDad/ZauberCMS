using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Parameters;

namespace ZauberCMS.Core.Content.Services;

/// <summary>A media picker's value in a block label: the picked items' names, in order, joined with ", ".</summary>
public class MediaPickerBlockLabelFormatter(IMediaService mediaService) : IBlockLabelValueFormatter
{
    /// <inheritdoc />
    public string EditorAlias => "ZauberCMS.MediaPicker";

    /// <inheritdoc />
    public async Task<string?> FormatAsync(BlockLabelValueContext context, CancellationToken cancellationToken = default)
    {
        var ids = context.Value.ToPickerIds();
        if (ids.Count == 0) return null;

        var items = await mediaService.QueryMediaAsync(new QueryMediaParameters
        {
            Ids = ids,
            AmountPerPage = ids.Count,
            Cached = true
        }, cancellationToken);
        var names = items.Items.ToDictionary(x => x.Id, x => x.Name);
        return string.Join(", ", ids.Select(id => names.GetValueOrDefault(id)).Where(n => !n.IsNullOrWhiteSpace()));
    }
}
