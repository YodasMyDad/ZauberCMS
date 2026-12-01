namespace ZauberCMS.Core.Content.Parameters;

/// <summary>
/// What <c>IContentService.GetContentPreviewAsync</c> looks up: a page by its id, as its saved draft (UI redesign
/// R3.12).
/// </summary>
public class GetContentPreviewParameters
{
    /// <summary>The page to preview.</summary>
    public Guid ContentId { get; set; }
}
