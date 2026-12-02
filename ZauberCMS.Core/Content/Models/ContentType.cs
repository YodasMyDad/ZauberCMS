using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Shared.Interfaces;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Core.Content.Models;

public class ContentType : ITreeItem
{
    /// <summary>
    /// Gets or sets the unique identifier of the content type.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid().NewSequentialGuid();

    /// <summary>
    /// Gets or sets the name of the content type.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets the description of the content type.
    /// </summary>
    public string? Description { get; set; }
    
    /// <summary>
    /// Gets or sets the alias of the content type.
    /// </summary>
    public string? Alias { get; set; }

    /// <summary>
    /// Gets or sets the icon for the content type
    /// </summary>
    public string? Icon { get; set; } = "description";

    /// <summary>
    /// Whether this content is used in BlockList or another modular way
    /// </summary>
    public bool IsElementType { get; set; }

    /// <summary>
    /// For an element type: how a block of this type is named in a block list, its label template. Text with
    /// property aliases in double braces (<c>{{question}}</c>), each shown as its value in plain text, and
    /// <c>{{$index}}</c> (from 0) or <c>{{$position}}</c> (from 1) for the block's place in its list. Empty: the
    /// block's name. Docs/BlockListEditor.md "Block labels".
    /// </summary>
    public string? BlockLabel { get; set; }

    /// <summary>
    /// Is this content type allowed at the tree route
    /// </summary>
    public bool AllowAtRoot { get; set; }
    
    /// <summary>
    /// Enables the list view of child content instead of them showing as child items in the tree
    /// </summary>
    public bool EnableListView { get; set; }
    
    /// <summary>
    /// A flag to return children when this page is rendered to save multiple content queries
    /// </summary>
    public bool IncludeChildren { get; set; }
    
    /// <summary>
    /// The id of the last person to update the content type 
    /// </summary>
    public Guid? LastUpdatedById { get; set; }
    public User? LastUpdatedBy { get; set; }
    
    /// <summary>
    /// Gets or sets the date and time when the entity was created.
    /// </summary>
    public DateTime? DateCreated { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Gets or sets the date and time when the entity was last updated.
    /// </summary>
    public DateTime? DateUpdated { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// The properties available on this ContentType
    /// </summary>
    public List<PropertyType> ContentProperties { get; set; } = [];

    /// <summary>
    /// The available Views for this ContentType that the user can select to display their content
    /// </summary>
    public List<string> AvailableContentViews { get; set; } = [];
    
    /// <summary>
    /// List of optionally allowed child content types
    /// </summary>
    public List<Guid> AllowedChildContentTypes { get; set; } = [];

    /// <summary>
    /// Whether a page of this type may hold a page of the type <paramref name="contentTypeId"/>: a type that names no
    /// <see cref="AllowedChildContentTypes"/> takes every type, as the admin's Create offers them all there; one that
    /// names some takes only those. The one rule a move or copy keeps in the content service and the admin's place
    /// picker greys places out by (ZA-842, RV-240); at the top level a type must be <see cref="AllowAtRoot"/>.
    /// </summary>
    /// <param name="contentTypeId">The id of the child page's content type.</param>
    public bool AllowsChildContentType(Guid contentTypeId) =>
        AllowedChildContentTypes is not { Count: > 0 } allowed || allowed.Contains(contentTypeId);

    /// <summary>
    /// Gets or sets the list of tabs associated with the content type.
    /// </summary>
    /// <remarks>
    /// Tabs are used to organize the properties of a content type into separate sections.
    /// Each tab represents a logical grouping of properties.
    /// </remarks>
    public List<Tab> Tabs { get; set; } = [new() {Id = Constants.Guids.ContentTypeSystemTabId, IsSystemTab = true, SortOrder = 100, Name = "System"}];
    
    // ReSharper disable once CollectionNeverUpdated.Global
    /// <summary>
    /// The Content items using this ContentType
    /// </summary>
    [JsonIgnore]
    public List<Content> LinkedContent { get; set; } = [];
    
    /// <summary>
    /// Parent element ID
    /// </summary>
    public Guid? ParentId { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the content type is treated as a folder.
    /// </summary>
    public bool IsFolder { get; set; }
    
    /// <summary>
    /// Gets or sets a value indicating if this is a composition type only
    /// </summary>
    public bool IsComposition { get; set; }

    /// <summary>
    /// Gets or sets the list of compositions associated with the content type.
    /// </summary>
    public List<Guid> CompositionIds { get; set; } = [];

    /// <summary>
    /// What uses the type: filled by <c>QueryContentTypesAsync</c> when the query sets
    /// <see cref="Parameters.QueryContentTypesParameters.IncludeUsage"/>, otherwise null. Not stored (Roadmap RB.7).
    /// </summary>
    [NotMapped]
    [JsonIgnore]
    public ContentTypeUsage? Usage { get; set; }

    /// <summary>
    /// Optional Image
    /// </summary>
    public Guid? MediaId { get; set; }
    
    [NotMapped] // Prevents property from being mapped to a DB column
    public string? MediaIdAsString
    {
        get => MediaId.ToString();
        set
        {
            if (string.IsNullOrEmpty(value))
            {
                MediaId = Guid.Empty;
            }
            else
            {
                // A bare id, or a media picker's value (a JSON array of ids, Roadmap D30)
                var ids = value.ToPickerIds();
                if (ids.Count != 0 || value.TrimStart().StartsWith('['))
                {
                    MediaId = ids.Count == 0 ? Guid.Empty : ids[0];
                }
            }
        }
    }
}