using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Mapping;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Membership.Parameters;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Core.Extensions;

public static class ContentExtensions
{
    
    /// <summary>
    /// The page's stored URL: the same as <see cref="Content.Models.Content.Url"/>, which it only returns.
    /// </summary>
    [Obsolete("Read the Content.Url property, which this returns unchanged, or NavigationManager.ToSiteUrl(content) " +
              "for the link (/blog, with a path base). Url() will be removed in a later major version (Roadmap D57).")]
    public static string? Url(this Content.Models.Content content) => content.Url;


    /// <summary>
    /// Gets navigation items making sure picked content is up to date: an item linked to a page has the page's link now
    /// (<c>/blog</c>, <see cref="Content.ContentUrl.NavigationItemUrl"/>), at every level, a value stored before v5 without
    /// the slash too; under a path base write it with <c>NavigationManager.ToSiteUrl(item.Url)</c> (ZA-941).
    /// </summary>
    /// <param name="content"></param>
    /// <param name="alias"></param>
    /// <param name="contentService"></param>
    /// <returns></returns>
    public static async Task<List<NavigationItem>> NavigationItems(this IHasPropertyValues content, string alias, IContentService contentService)
    {
        var navItems = content.GetValue<List<NavigationItem>>(alias);
        if (navItems?.Count > 0)
        {
            await ProcessNavigationItems(navItems, contentService);
        }
        return navItems ?? [];
    }

    private static async Task ProcessNavigationItems(List<NavigationItem> navItems, IContentService contentService)
    {
        // Collect all ContentIds from this level
        var navWithContent = navItems.Where(x => x.ContentId != null).Select(x => x.ContentId!.Value).ToList();
    
        // Process this level's ContentIds
        if (navWithContent.Count > 0)
        {
            var contentItems = await contentService.QueryContentAsync(new QueryContentParameters
            {
                Ids = navWithContent,
                AmountPerPage = navWithContent.Count,
                Cached = true
            });
            var dictContentItems = contentItems.Items.ToDictionary(x => x.Id, x => x);
        
            foreach (var navigationItem in navItems)
            {
                if (navigationItem.ContentId != null)
                {
                    // The page's link (/blog), or the stored URL as a link when the page is not found: a site writes it
                    // into an href as it is (ZA-941, UI redesign RV-255)
                    navigationItem.Url = Content.ContentUrl.NavigationItemUrl(navigationItem,
                        dictContentItems.GetValueOrDefault(navigationItem.ContentId.Value));
                }
            
                // Recursively process children if they exist
                if (navigationItem.Children?.Count > 0)
                {
                    await ProcessNavigationItems(navigationItem.Children, contentService);
                }
            }
        }
        // If there are no ContentIds at this level but there might be children to process
        else
        {
            foreach (var navigationItem in navItems)
            {
                if (navigationItem.Children?.Count > 0)
                {
                    await ProcessNavigationItems(navigationItem.Children, contentService);
                }
            }
        }
    }

    
    /// <summary>
    /// Get a value from a content property
    /// </summary>
    /// <param name="content">Content item</param>
    /// <param name="alias">The property alias</param>
    /// <typeparam name="T">The type you expect the value in</typeparam>
    /// <returns></returns>
    public static T? GetValue<T>(this IHasPropertyValues content, string alias)
    {
        return content.ContentValues().TryGetValue(alias, out var contentValue) ? contentValue.ToValue<T>() : default;
    }

    /// <summary>
    /// Retrieves a collection of content blocks based on the specified alias and associated content IDs.
    /// </summary>
    /// <param name="content">The content instance implementing <see cref="IHasPropertyValues"/>.</param>
    /// <param name="alias">The alias of the property containing the block IDs.</param>
    /// <param name="contentService">The service for querying content blocks.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains a collection of content blocks.</returns>
    public static async Task<IEnumerable<Content.Models.Content>> GetBlocks(this IHasPropertyValues content,
        string alias,
        IContentService contentService)
    {
        // The blocks' own ids, in either format the list is stored in (ids, or pairs with settings rows: R4.10a);
        // empty and repeated ids are left out
        var ids = BlockListValue.Parse(content.GetValue<string>(alias)).ContentIds.ToList();
        if (ids.Count == 0) return [];

        if (content is Content.Models.Content { IsPreview: true })
        {
            return await GetPreviewBlocks(ids, contentService);
        }

        var blockList =
            await contentService.QueryContentAsync(new QueryContentParameters
            {
                Ids = ids,
                AmountPerPage = ids.Count, // Don't truncate large block lists
                NestedFilter = BaseQueryContentParameters.NestedContentFilter.Only,
                // Every page view renders its block lists: cached under the Content prefix, which every content
                // save clears (ZA-057). The items are shared: don't change them.
                Cached = true
            });
        // Ensure the returned items are in the same order as the input ids
        var dict = blockList.Items.ToDictionary(x => x.Id, x => x);
        return ids.Where(dict.ContainsKey).Select(id => dict[id]);
    }

    /// <summary>
    /// The blocks of a page the preview shows (<see cref="Content.Models.Content.IsPreview"/>, UI redesign R3.12), as
    /// the page will show them once its draft is published: each block's saved draft (from a "Save only") over its
    /// row, then only those switched on, in the list's order. Each is marked as a preview too, so the block lists
    /// inside a block are read the same way. Not cached: drafts change with every save, and nothing read here may
    /// reach the live lookups' cache entries.
    /// </summary>
    private static async Task<IEnumerable<Content.Models.Content>> GetPreviewBlocks(List<Guid> ids,
        IContentService contentService)
    {
        var result = await contentService.QueryContentAsync(new QueryContentParameters
        {
            Ids = ids,
            AmountPerPage = ids.Count,
            // A block only the draft reaches, or one the draft switches on, is not published yet
            IncludeUnpublished = true,
            NestedFilter = BaseQueryContentParameters.NestedContentFilter.Only
        });

        var blocks = new Dictionary<Guid, Content.Models.Content>();
        foreach (var stored in result.Items)
        {
            var block = stored;
            if (stored.UnpublishedContent != null)
            {
                // The draft on a copy, with the row's type, as a live block has it for its view
                block = stored.UnpublishedContent.JsonContent.MapBlockDraftTo(stored.MapToNew());
                block.ContentType = stored.ContentType;
            }

            if (block.Published)
            {
                block.IsPreview = true;
                blocks[block.Id] = block;
            }
        }

        return ids.Where(blocks.ContainsKey).Select(id => blocks[id]).ToList();
    }
    
    /// <summary>
    /// Retrieves a collection of content blocks based on the specified alias and associated content IDs.
    /// Optionally includes in-memory pending changes for preview rendering.
    /// </summary>
    /// <param name="content">The content instance implementing <see cref="IHasPropertyValues"/>.</param>
    /// <param name="alias">The alias of the property containing the block IDs.</param>
    /// <param name="contentService">The service for querying content blocks.</param>
    /// <param name="includePendingChanges">For admin previews: the blocks as the editor shows them. Unsaved blocks
    /// in <c>PendingBlockListChanges</c> win; the others are read with their pending draft, unpublished ones included.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains a collection of content blocks.</returns>
    public static async Task<IEnumerable<Content.Models.Content>> GetBlocks(this IHasPropertyValues content,
        string alias,
        IContentService contentService,
        bool includePendingChanges)
    {
        // If not checking pending changes, use the original efficient method
        if (!includePendingChanges)
        {
            return await content.GetBlocks(alias, contentService);
        }

        // Admin preview path - check for pending changes first
        var ids = BlockListValue.Parse(content.GetValue<string>(alias)).ContentIds.ToList();
        if (ids.Count == 0) return [];

        // Unsaved blocks the admin editor put on this copy win; the others come from the database, as the editor
        // shows them (with a pending draft from "Save only", unpublished ones included)
        var pendingChanges = content is Content.Models.Content contentModel &&
                             contentModel.PendingBlockListChanges.TryGetValue(alias, out var pending)
            ? pending
            : new Dictionary<Guid, Content.Models.Content>();

        var storedIds = ids.Where(id => !pendingChanges.ContainsKey(id)).ToList();
        var stored = new Dictionary<Guid, Content.Models.Content>();
        if (storedIds.Count > 0)
        {
            // Unpublished blocks too: the preview shows what the editor shows
            var result = await contentService.QueryContentAsync(new QueryContentParameters
            {
                Ids = storedIds,
                AmountPerPage = storedIds.Count,
                IncludeUnpublished = true,
                NestedFilter = BaseQueryContentParameters.NestedContentFilter.Only
            });
            // A block with a pending draft shows the draft, as in the editor (on a copy with its type: the result may be cached)
            stored = result.Items.ToDictionary(x => x.Id, x =>
            {
                if (x.UnpublishedContent == null) return x;
                var draft = x.UnpublishedContent.JsonContent.MapBlockDraftTo(x.MapToNew());
                draft.ContentType = x.ContentType;
                return draft;
            });
        }

        return ids.Select(id => pendingChanges.TryGetValue(id, out var unsaved) ? unsaved
                : stored.GetValueOrDefault(id))
            .Where(x => x != null)
            .Select(x => x!)
            .ToList();
    }

    /// <summary>
    /// The blocks of a Block List property, each with its settings row (UI redesign R4.10e, Lee's B2), in the list's
    /// order, read in one query cached under the Content prefix (which every content save clears), as
    /// <see cref="GetBlocks(IHasPropertyValues, string, IContentService)"/> reads the blocks: published blocks only,
    /// with their live values. A settings row has no publish state of its own: it comes with its block. On a page's
    /// preview (<see cref="Content.Models.Content.IsPreview"/>) the blocks and their settings are read as the page will
    /// show them once its draft is published, and not cached. Render each with
    /// <c>&lt;RenderBlock Content="@item.Block" Settings="@item.Settings" … /&gt;</c>.
    /// </summary>
    /// <param name="content">The page or block that holds the list.</param>
    /// <param name="alias">The Block List property's alias.</param>
    /// <param name="contentService">The content service.</param>
    public static async Task<IReadOnlyList<BlockItem>> GetBlockItems(this IHasPropertyValues content, string alias,
        IContentService contentService)
    {
        var list = BlockListValue.Parse(content.GetValue<string>(alias));
        if (list.Entries.Count == 0) return [];

        var preview = content is Content.Models.Content { IsPreview: true };
        var ids = list.ReferencedIds.ToList();
        var result = await contentService.QueryContentAsync(new QueryContentParameters
        {
            Ids = ids,
            AmountPerPage = ids.Count,
            // Settings rows whatever their own flag; the blocks are filtered by theirs below
            IncludeUnpublished = true,
            NestedFilter = BaseQueryContentParameters.NestedContentFilter.Only,
            // Every page view renders its block lists (ZA-057); the items are shared then: don't change them. A
            // preview reads drafts, which change with every save, and marks its rows
            Cached = !preview
        });
        var rows = result.Items.ToDictionary(x => x.Id, x => preview ? AsPreviewRow(x) : x);
        return PairBlocks(list, rows, publishedOnly: true);
    }

    /// <summary>
    /// <see cref="GetBlockItems(IHasPropertyValues, string, IContentService)"/>, or for an admin preview
    /// (<paramref name="includePendingChanges"/>) the blocks and their settings as the editor shows them: the unsaved
    /// ones in <c>PendingBlockListChanges</c> win, the others are read with their pending draft, unpublished blocks
    /// included, as <see cref="GetBlocks(IHasPropertyValues, string, IContentService, bool)"/> reads them.
    /// </summary>
    public static async Task<IReadOnlyList<BlockItem>> GetBlockItems(this IHasPropertyValues content, string alias,
        IContentService contentService, bool includePendingChanges)
    {
        if (!includePendingChanges)
        {
            return await content.GetBlockItems(alias, contentService);
        }

        var list = BlockListValue.Parse(content.GetValue<string>(alias));
        if (list.Entries.Count == 0) return [];

        var rows = content is Content.Models.Content contentModel &&
                   contentModel.PendingBlockListChanges.TryGetValue(alias, out var pending)
            ? new Dictionary<Guid, Content.Models.Content>(pending)
            : new Dictionary<Guid, Content.Models.Content>();
        var storedIds = list.ReferencedIds.Where(id => !rows.ContainsKey(id)).ToList();
        if (storedIds.Count > 0)
        {
            var result = await contentService.QueryContentAsync(new QueryContentParameters
            {
                Ids = storedIds,
                AmountPerPage = storedIds.Count,
                IncludeUnpublished = true,
                NestedFilter = BaseQueryContentParameters.NestedContentFilter.Only
            });
            // A row with a pending draft shows the draft, as in the editor (on a copy with its type: the result may be cached)
            foreach (var row in result.Items)
            {
                if (row.UnpublishedContent == null)
                {
                    rows[row.Id] = row;
                    continue;
                }

                var draft = row.UnpublishedContent.JsonContent.MapBlockDraftTo(row.MapToNew());
                draft.ContentType = row.ContentType;
                rows[row.Id] = draft;
            }
        }

        return PairBlocks(list, rows, publishedOnly: false);
    }

    // Each block of the list that was read (published, when asked) with its settings row, in the list's order
    private static List<BlockItem> PairBlocks(BlockListValue list,
        Dictionary<Guid, Content.Models.Content> rows, bool publishedOnly)
    {
        var items = new List<BlockItem>();
        foreach (var entry in list.Entries)
        {
            if (!rows.TryGetValue(entry.ContentId, out var block) || (publishedOnly && !block.Published)) continue;
            items.Add(new BlockItem(block,
                entry.SettingsId is { } settingsId ? rows.GetValueOrDefault(settingsId) : null));
        }

        return items;
    }

    // A row as its page's preview shows it: its saved draft over it (on a copy, with the row's type), marked as a
    // preview so the lists inside it are read the same way
    private static Content.Models.Content AsPreviewRow(Content.Models.Content stored)
    {
        var row = stored;
        if (stored.UnpublishedContent != null)
        {
            row = stored.UnpublishedContent.JsonContent.MapBlockDraftTo(stored.MapToNew());
            row.ContentType = stored.ContentType;
        }

        row.IsPreview = true;
        return row;
    }
    
    /// <summary>
    /// Retrieves a list of media items from a content property.
    /// </summary>
    /// <param name="content">The content item that holds the media property.</param>
    /// <param name="alias">The alias of the media property to fetch.</param>
    /// <param name="mediaService">The mediator to send queries to retrieve media information.</param>
    /// <param name="fallBackUrl">A fallback URL to use if no media is found, in the form a media item's URL has
    /// (<c>assets/img/header.jpg</c>, read against the page's base address, so it keeps a path base).</param>
    /// <returns>The media in the order the editor chose (recycled media left out); when there is none, a list holding
    /// one item with the fallback URL, or an empty list.</returns>
    public static async Task<List<Media.Models.Media>> GetMediaItems(this IHasPropertyValues content, string? alias,
        IMediaService mediaService, string? fallBackUrl = null)
    {
        if (!string.IsNullOrEmpty(alias))
        {
            var mediaIds = content.GetValue<string>(alias).ToPickerIds();
            if (mediaIds.Count != 0)
            {
                // Cached: every page view reads its pickers (ZA-057)
                var result = await mediaService.QueryMediaAsync(new QueryMediaParameters
                    { Ids = mediaIds, AmountPerPage = mediaIds.Count, Cached = true });
                var media = result.Items.InPickerOrder(mediaIds, x => x.Id);
                if (media.Count != 0)
                {
                    return media;
                }
            }
        }

        if (!fallBackUrl.IsNullOrWhiteSpace())
        {
            return [new Media.Models.Media{Name = fallBackUrl, Url = fallBackUrl}];
        }
        
        return [];
    }
    
    
    /// <summary>
    /// The pages a content picker holds, in the order the editor chose. Only published pages that are not in the
    /// recycle bin and are not under a page that is unpublished or in it, as a visitor would see them (ZA-960).
    /// </summary>
    public static async Task<List<Content.Models.Content>> GetContentItems(this IHasPropertyValues content, string? propertyAlias, IContentService contentService)
    {
        if (!string.IsNullOrEmpty(propertyAlias))
        {
            var ids = content.GetValue<string>(propertyAlias).ToPickerIds();
            if (ids.Count != 0)
            {
                var result = await contentService.QueryContentAsync(new QueryContentParameters
                    { Ids = ids, AmountPerPage = ids.Count, Cached = true });
                return (await OnLivePathAsync(result.Items, contentService)).InPickerOrder(ids, x => x.Id);
            }
        }

        return [];
    }

    /// <summary>
    /// <paramref name="pages"/> without those under a page that is not published or is in the recycle bin: the front
    /// end doesn't serve them, so a link to one would be a 404 (ZA-960, RV-265), as Umbraco's published cache gives no
    /// document whose ancestor path isn't published. A page above that is not stored is not counted, as the URL
    /// lookup doesn't count it. One cached query for all their ancestors, none when every page is at the root.
    /// </summary>
    internal static async Task<List<Content.Models.Content>> OnLivePathAsync(IEnumerable<Content.Models.Content> pages,
        IContentService contentService)
    {
        var list = pages.ToList();
        // Per item, not keyed by id: a replaced content service may give one page twice
        var ancestors = list.Select(p => Content.ContentPublishRules.AncestorIds(p.Id, p.ParentId, p.Path)).ToList();
        var ancestorIds = ancestors.SelectMany(a => a).Distinct().ToList();
        if (ancestorIds.Count == 0)
        {
            return list;
        }

        var stored = await contentService.QueryContentAsync(new QueryContentParameters
        {
            Ids = ancestorIds,
            AmountPerPage = ancestorIds.Count,
            IncludeUnpublished = true,
            IncludeDeleted = true,
            Cached = true
        });
        var notLive = stored.Items.Where(a => !a.Published || a.Deleted).Select(a => a.Id).ToHashSet();
        return notLive.Count == 0 ? list : list.Where((_, i) => !ancestors[i].Exists(notLive.Contains)).ToList();
    }

    /// <summary>The users a property holds, in stored order.</summary>
    public static async Task<List<User>> GetUsers(this IHasPropertyValues content, string propertyAlias, IMembershipService membershipService)
    {
        if (!string.IsNullOrEmpty(propertyAlias))
        {
            var ids = content.GetValue<string>(propertyAlias).ToPickerIds();
            if (ids.Count != 0)
            {
                var result = await membershipService.QueryUsersAsync(new QueryUsersParameters { Ids = ids, AmountPerPage = ids.Count, Cached = true});
                return result.Items.InPickerOrder(ids, x => x.Id);
            }
        }

        return [];
    }

    /// <summary>
    /// Extension to get a single user
    /// </summary>
    /// <param name="content">The content containing user data</param>
    /// <param name="propertyAlias">The property alias to retrieve user ids</param>
    /// <param name="membershipService">The membershipService to handle user queries</param>
    /// <returns>A single user or null if no users are found</returns>
    public static async Task<User?> GetUser(this IHasPropertyValues content, string propertyAlias, IMembershipService membershipService)
    {
        return (await content.GetUsers(propertyAlias, membershipService)).FirstOrDefault();
    }


    /// <summary>
    /// Extension to get a single media item
    /// </summary>
    /// <param name="content">The content containing media data</param>
    /// <param name="propertyAlias">The property alias to retrieve media ids</param>
    /// <param name="mediaService">The mediaService to handle media queries</param>
    /// <param name="fallBackUrl"></param>
    /// <returns>A single media item or null if no media items are found</returns>
    public static async Task<Media.Models.Media?> GetMedia(this IHasPropertyValues content, string propertyAlias, IMediaService mediaService, string? fallBackUrl = null)
    {
        return (await content.GetMediaItems(propertyAlias, mediaService, fallBackUrl)).FirstOrDefault();
    }

    /// <summary>
    /// Extension to get a single content item
    /// </summary>
    /// <param name="content">The content containing content data</param>
    /// <param name="propertyAlias">The property alias to retrieve content ids</param>
    /// <param name="contentService">The content service</param>
    /// <returns>A single content item or null if no content items are found</returns>
    public static async Task<Content.Models.Content?> GetContent(this IHasPropertyValues content, string propertyAlias, IContentService contentService)
    {
        return (await content.GetContentItems(propertyAlias, contentService)).FirstOrDefault();
    }

    /// <summary>
    /// Provides methods to generate slugs from given strings, conforming to specific configuration settings.
    /// </summary>
    private static readonly SlugHelper SlugHelper = new(new SlugHelper.Config
    {
        CharacterReplacements = new Dictionary<string, string> {{" ", ""}}
    });
    
    /// <summary>
    /// Content alias creator
    /// </summary>
    /// <param name="name"></param>
    /// <returns></returns>
    public static string ToAlias(this string? name)
    {
        return name != null ? SlugHelper.GenerateSlug(name) : string.Empty;
    }
}