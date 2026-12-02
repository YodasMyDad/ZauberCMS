namespace ZauberCMS.Core.Content.Parameters;

/// <summary>Which page <c>IContentPublishingService.UnpublishContentAsync</c> takes off the site (ZA-902).</summary>
public class UnpublishContentParameters
{
    /// <summary>The page: as it is stored, never a copy an editor has open.</summary>
    public Guid ContentId { get; set; }
}
