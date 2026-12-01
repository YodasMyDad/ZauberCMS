using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Languages.Models;
using ZauberCMS.Core.Membership.Models;

namespace ZauberCMS.Core.Content.Models;

public class Content : IContent<ContentPropertyValue>, IHasPropertyValues
{
    public Guid Id { get; set; } = Guid.NewGuid().NewSequentialGuid();

    /// <summary>
    /// The name of the content
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// The page's URL as stored: lower case, without slashes around it (<c>blog/my-post</c>); empty for a block,
    /// which has no URL. The front-end lookup compares the address with it. A link to the page on the site is
    /// <c>ContentUrl.SiteRelative(content)</c> (<c>/blog/my-post</c>), in a component's <c>href</c>
    /// <c>NavigationManager.ToSiteUrl(content)</c>, which keeps a path base (D140). Set it to change the page's
    /// address; the save makes it unique (Roadmap D57).
    /// </summary>
    public string? Url { get; set; }

    /// <summary>
    /// ContentType ID for this content
    /// </summary>
    public Guid ContentTypeId { get; set; }

    public ContentType? ContentType { get; set; }
    public string? ContentTypeAlias { get; set; }

    
    /// <summary>
    /// The id of the last person to update the content 
    /// </summary>
    public Guid? LastUpdatedById { get; set; }
    
    /// <summary>
    /// Last updated by User object
    /// </summary>
    public User? LastUpdatedBy { get; set; }

    /// <summary>
    /// The id of the user who created the content (Umbraco's creator): set by the save that creates it, and by a copy
    /// to whoever copies it, from the signed-in user, and kept by every save after that. Null for content created
    /// with nobody signed in and for content stored before ZauberCMS kept it. Read the user with
    /// <c>membershipService.GetUser(content.CreatedById)</c>, as <see cref="LastUpdatedById"/> is read.
    /// </summary>
    public Guid? CreatedById { get; set; }

    /// <summary>
    /// Id of any unpublished content
    /// </summary>
    public Guid? UnpublishedContentId { get; set; }
    
    /// <summary>
    /// The unpublished content object
    /// </summary>
    [JsonIgnore]
    public UnpublishedContent? UnpublishedContent { get; set; }
    
    /// <summary>
    /// The path for this content in the content tree
    /// </summary>
    public List<Guid> Path { get; set; } = [];

    /// <summary>
    /// The sort order
    /// </summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// Is this content allowed in the root of the tree
    /// </summary>
    public bool IsRootContent { get; set; }
    
    /// <summary>
    /// Whether this content item is published or not
    /// </summary>
    public bool Published { get; set; }
    
    /// <summary>
    /// Whether this content is set as deleted
    /// </summary>
    public bool Deleted { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the content should be hidden from navigation.
    /// </summary>
    public bool HideFromNavigation { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether this content is nested (used within block lists).
    /// Nested content is excluded from regular content queries by default.
    /// </summary>
    public bool IsNestedContent { get; set; }
    
    /// <summary>
    /// Redirects behind the scenes to another content node
    /// </summary>
    public Guid? InternalRedirectId { get; set; }

    [NotMapped] // Prevents property from being mapped to a DB column
    public string? InternalRedirectIdAsString
    {
        get => InternalRedirectId.ToString();
        set
        {
            if (string.IsNullOrEmpty(value))
            {
                InternalRedirectId = Guid.Empty;
            }
            else
            {
                // A bare id, or a content picker's value (a JSON array of ids, Roadmap D30)
                var ids = value.ToPickerIds();
                if (ids.Count != 0 || value.TrimStart().StartsWith('['))
                {
                    InternalRedirectId = ids.Count == 0 ? Guid.Empty : ids[0];
                }
            }
        }
    }

    /// <summary>
    /// The id of the parent content node if there is one
    /// </summary>
    public Guid? ParentId { get; set; }
    
    public Content? Parent { get; set; }
    
    /// <summary>
    /// If this content related to another content item 
    /// </summary>
    public Guid? RelatedContentId { get; set; }

    /// <summary>
    /// The date and time when the content was created.
    /// </summary>
    public DateTime DateCreated { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Gets or sets the date and time of the last update for the content.
    /// </summary>
    public DateTime DateUpdated { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// The component used to render the content
    /// </summary>
    public string ViewComponent { get; set; } = string.Empty;

    /// <summary>
    /// Manually set language of the page
    /// </summary>
    public Guid? LanguageId { get; set; }
    
    /// <summary>
    /// Manually set Language of the page
    /// </summary>
    public Language? Language { get; set; }
    
    /// <summary>
    /// The content properties
    /// </summary>
    public List<ContentPropertyValue> PropertyData { get; set; } = [];

    private Dictionary<string, string>? _contentValues;

    public Dictionary<string, string> ContentValues()
    {
        return _contentValues ??= PropertyData.ToValuesByAlias(x => x.Alias, x => x.Value);
    }
    
    /// <summary>
    /// Invalidates the cached ContentValues dictionary when PropertyData is modified.
    /// Must be called after any in-memory modification to PropertyData values.
    /// </summary>
    public void InvalidateContentValuesCache()
    {
        _contentValues = null;
    }

    /// <summary>
    /// If parent ids are set this could have children
    /// </summary>
    [JsonIgnore]
    public List<Content> Children { get; set; } = [];
    
    /// <summary>
    /// If parent ids are set this could have children
    /// </summary>
    [JsonIgnore]
    public List<Audit.Models.Audit> Audits { get; set; } = [];
    
    [JsonIgnore]
    public List<ContentRole> ContentRoles { get; set; } = [];
    
    /// <summary>
    /// Unsaved blocks for admin previews, by block list property alias, then block id. The admin editor fills it on
    /// the copy of a block it hands to an <c>IContentBlockPreview</c>, so
    /// <c>GetBlocks(alias, contentService, includePendingChanges: true)</c> shows edits before the page is saved.
    /// Never stored; don't set it yourself.
    /// </summary>
    [NotMapped]
    [JsonIgnore]
    public Dictionary<string, Dictionary<Guid, Content>> PendingBlockListChanges { get; set; } = new();

    /// <summary>
    /// True on a page the preview shows (<c>/admin/content/preview/{id}</c>, UI redesign R3.12) and on the blocks read
    /// from it: its saved draft, not the live page. <c>GetBlocks</c> then gives each block as its saved draft (a block
    /// switched off left out), so a view needs no change for the preview. A view or layout can read it, for example to
    /// leave out the site's analytics for an editor's preview. Never stored, and only ZauberCMS sets it.
    /// </summary>
    [NotMapped]
    [JsonIgnore]
    public bool IsPreview { get; internal set; }
}