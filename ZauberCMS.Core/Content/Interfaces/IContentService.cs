using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Core.Content.Interfaces;

public interface IContentService
{
    Task<Models.Content?> GetContentAsync(GetContentParameters parameters, CancellationToken cancellationToken = default);
    /// <summary>
    /// Creates or updates a content item. A save of its values saves the item and its blocks as one change: one
    /// transaction, one audit entry, one version taken after the blocks are written; blocks the new values no longer
    /// reach are deleted with everything below them (<see cref="SaveContentParameters.Blocks"/>). With
    /// <see cref="SaveContentParameters.SaveUnpublishedOnly"/> the item and its edited blocks get drafts and the live
    /// site does not change; without it, pending drafts of the item's blocks are published too. A save with
    /// <see cref="SaveContentParameters.ExcludePropertyData"/> (sort, move, restore, …) changes only where or how
    /// the item is shown. Does not raise <c>AppState</c> events; the caller does, once, for the item.
    /// </summary>
    Task<HandlerResult<Models.Content>> SaveContentAsync(SaveContentParameters parameters, CancellationToken cancellationToken = default);
    Task<PaginatedList<Models.Content>> QueryContentAsync(QueryContentParameters parameters, CancellationToken cancellationToken = default);
    Task<HandlerResult<Models.Content>> DeleteContentAsync(DeleteContentParameters parameters, CancellationToken cancellationToken = default);
    Task<HandlerResult<Models.Content>> CopyContentAsync(CopyContentParameters parameters, CancellationToken cancellationToken = default);
    Task<EntryModel> GetContentFromRequestAsync(GetContentFromRequestParameters parameters, CancellationToken cancellationToken = default);

    /// <summary>
    /// A page as its preview shows it (UI redesign R3.12): its saved draft (the stored draft's name, URL, view and
    /// values over the live page; a page that was never published as it is saved), with its language and
    /// dictionary, as <see cref="GetContentFromRequestAsync"/> gives a live page. Any saved page that is not in the
    /// recycle bin and not a block; its internal redirect is followed, to that page's saved draft. The preview is on
    /// the admin's address, so no domain applies: the language is the nearest set on the page or above it, else the
    /// site's default (as Umbraco's preview takes the nearest culture-only domain). Never cached; the content has
    /// <see cref="Models.Content.IsPreview"/> set, so its block lists show their saved drafts too. An empty model when
    /// there is no such page. The caller checks access (Roadmap D27): the preview route is for users who may open
    /// Content. The default implementation, for a class that implements <see cref="IContentService"/> itself (RV-157,
    /// as RV-51), refuses with <see cref="NotSupportedException"/>, so that class still compiles and its preview says why.
    /// </summary>
    Task<EntryModel> GetContentPreviewAsync(GetContentPreviewParameters parameters, CancellationToken cancellationToken = default) =>
        Task.FromException<EntryModel>(new NotSupportedException(
            $"{GetType().FullName} does not implement {nameof(IContentService)}.{nameof(GetContentPreviewAsync)}, which the page preview needs."));

    Task<ContentType?> GetContentTypeAsync(GetContentTypeParameters parameters, CancellationToken cancellationToken = default);
    Task<HandlerResult<ContentType>> SaveContentTypeAsync(SaveContentTypeParameters parameters, CancellationToken cancellationToken = default);
    Task<PaginatedList<ContentType>> QueryContentTypesAsync(QueryContentTypesParameters parameters, CancellationToken cancellationToken = default);
    Task<HandlerResult<ContentType>> DeleteContentTypeAsync(DeleteContentTypeParameters parameters, CancellationToken cancellationToken = default);
    Task<string?> ExportContentTypeAsync(string alias, bool includeContent = false, CancellationToken cancellationToken = default);
    Task<HandlerResult<ContentType>> ImportContentTypeAsync(string json, CancellationToken cancellationToken = default);

    /// <summary>
    /// Imports a content type package. A package whose alias a type on the site has is refused unless
    /// <see cref="ImportContentTypeParameters.UpdateExisting"/> is set (R5.18); then, with
    /// <see cref="ImportContentTypeParameters.AllowRemovals"/> off (the default), an import that would delete content
    /// is refused, its result saying what it would delete. A file that isn't a package is refused. The package's pages
    /// are imported only with <see cref="ImportContentTypeParameters.IncludeContent"/>; without it the type is imported
    /// alone and a warning says how many pages were left out (the <c>string</c> overload imports the type alone too;
    /// UI redesign p5f, ZA-1280). The default implementation, for an implementation written before it, imports the
    /// package as the <c>string</c> overload does.
    /// </summary>
    Task<HandlerResult<ContentType>> ImportContentTypeAsync(ImportContentTypeParameters parameters,
        CancellationToken cancellationToken = default) =>
        ImportContentTypeAsync(parameters.Json, cancellationToken);

    Task<Domain> GetDomainAsync(GetDomainParameters parameters, CancellationToken cancellationToken = default);
    Task<HandlerResult<Domain>> SaveDomainAsync(SaveDomainParameters parameters, CancellationToken cancellationToken = default);
    Task<PaginatedList<Domain>> QueryDomainAsync(QueryDomainParameters parameters, CancellationToken cancellationToken = default);
    Task<HandlerResult<Domain?>> DeleteDomainAsync(DeleteDomainParameters parameters, CancellationToken cancellationToken = default);

    Task<bool> AnyContentAsync(CancellationToken cancellationToken = default);
    Task<bool> HasChildContentAsync(HasChildContentParameters parameters, CancellationToken cancellationToken = default);
    Task<bool> HasChildContentTypeAsync(HasChildContentTypeParameters parameters, CancellationToken cancellationToken = default);
    Task<Dictionary<object, string>> GetContentLanguagesAsync(GetContentLanguagesParameters parameters, CancellationToken cancellationToken = default);
    Task<List<Domain>> GetCachedDomainsAsync(CachedDomainsParameters parameters, CancellationToken cancellationToken = default);
    Task<HandlerResult<UnpublishedContent>> ClearUnpublishedContentAsync(ClearUnpublishedContentParameters parameters, CancellationToken cancellationToken = default);

    /// <summary>
    /// Public access: sets the roles that may see a page on the page and every page below it, in one transaction
    /// (one audit row; the <c>ContentRole</c> save hooks run, no content versions are made). Refused when an
    /// ancestor already restricts access. An empty list removes the restriction.
    /// </summary>
    Task<HandlerResult<Models.Content>> SetContentRolesAsync(SetContentRolesParameters parameters, CancellationToken cancellationToken = default);

    /// <summary>
    /// A page of an admin content tree node (a page's children, or the root pages), in sort order, without property
    /// values or children, with which of them have children (Roadmap D26). Blocks are left out; recycled pages are
    /// listed only with <c>InRecycleBin</c>, and then only they are. With <c>TargetId</c>, the page around that item
    /// (Roadmap D320, Umbraco's tree "siblings").
    /// </summary>
    Task<TreeLevel<Models.Content>> GetContentTreeLevelAsync(ContentTreeLevelParameters parameters, CancellationToken cancellationToken = default);
    Task<DataGridResult<Models.Content>> GetDataGridContentAsync(DataGridContentParameters parameters, CancellationToken cancellationToken = default);
    Task<HandlerResult<int>> CleanupOrphanedRelatedContentAsync(CleanupOrphanedRelatedContentParameters parameters, CancellationToken cancellationToken = default);
}