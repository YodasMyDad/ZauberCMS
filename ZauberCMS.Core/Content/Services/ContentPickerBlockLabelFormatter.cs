using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;

namespace ZauberCMS.Core.Content.Services;

/// <summary>A content picker's value in a block label: the picked pages' names, in order, joined with ", ".</summary>
public class ContentPickerBlockLabelFormatter(IContentService contentService) : IBlockLabelValueFormatter
{
    /// <inheritdoc />
    public string EditorAlias => "ZauberCMS.ContentPicker";

    /// <inheritdoc />
    public async Task<string?> FormatAsync(BlockLabelValueContext context, CancellationToken cancellationToken = default)
    {
        var ids = context.Value.ToPickerIds();
        if (ids.Count == 0) return null;

        var items = await contentService.QueryContentAsync(new QueryContentParameters
        {
            Ids = ids,
            AmountPerPage = ids.Count,
            IncludeUnpublished = true,
            Cached = true
        }, cancellationToken);
        var names = items.Items.ToDictionary(x => x.Id, x => x.Name);
        return string.Join(", ", ids.Select(id => names.GetValueOrDefault(id)).Where(n => !n.IsNullOrWhiteSpace()));
    }
}
