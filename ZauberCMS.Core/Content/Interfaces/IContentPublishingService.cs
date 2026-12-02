using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Core.Content.Interfaces;

/// <summary>
/// Publishing more than one page at a time (Roadmap R3.13, SB2), and taking a page off the site (ZA-902). Each page is
/// published through <see cref="IContentService.SaveContentAsync"/>, the path every publish takes, so the parent rule
/// (R3.6), the save hooks, the audit row and the version are the same as for a page published on its own. Services do
/// no authorisation (Roadmap D27): the caller checks that the signed-in user may open the Content section first.
/// Registered as a scoped service; a site can replace it.
/// </summary>
public interface IContentPublishingService
{
    /// <summary>
    /// Publishes the saved version of a page and of the pages under it, top-down in tree order, as Umbraco's
    /// <c>ContentService.PublishBranch</c> does: the page's stored values with its saved draft over them (never what
    /// an editor has open and not saved). Pages in the recycle bin and blocks are not part of it.
    /// <list type="bullet">
    /// <item>If the page itself can't be published (a page above it isn't published, it is in the recycle bin, or it
    /// fails validation or a save hook), nothing is: <c>Success</c> is false and <c>Messages</c> says why.</item>
    /// <item>A page under it that isn't published yet (a draft) is left as it is, with every page under it, unless
    /// <see cref="PublishContentWithDescendantsParameters.IncludeUnpublished"/> is set.</item>
    /// <item>A published page with nothing saved over it is already published: it is not saved again.</item>
    /// <item>A page that fails validation (the discovered <c>IValidate&lt;Content&gt;</c>) or a save hook is not
    /// published, and neither is any page under it; the result gives each with its reason.</item>
    /// </list>
    /// Progress is reported before each page (<see cref="PublishContentWithDescendantsParameters.Progress"/>).
    /// </summary>
    /// <returns>The summary in <c>Entity</c>, also when nothing was published.</returns>
    Task<HandlerResult<PublishWithDescendantsResult>> PublishContentWithDescendantsAsync(
        PublishContentWithDescendantsParameters parameters, CancellationToken cancellationToken = default);

    /// <summary>
    /// Takes the stored page off the site, as Umbraco's <c>ContentService.Unpublish</c> does (ZA-902, RV-235): only its
    /// published state changes, never its values, and nothing an editor has open and not saved is saved with it. No
    /// field validation runs, so a page with an empty required field can be taken off. A saved draft over the page
    /// stays a draft (Umbraco keeps the edited version as the document's current one). The <c>Content</c> save hooks
    /// run for the row (an <c>IBeforeEntitySave</c> veto stops it) and the audit row ("… Unpublished …") is written in
    /// the same change; no version is made, since no value changed. The pages under it keep their own published state,
    /// as Umbraco leaves them, and are not served while it is unpublished, as Umbraco's published cache serves no page
    /// whose ancestor path isn't published (ZA-960): publishing it again brings them back. Raises no events: the caller
    /// does (<c>AppState.NotifyContentSaved</c>).
    /// <list type="bullet">
    /// <item>A page not found, a block or a page in the recycle bin: <c>Success</c> is false (<c>content_notFound</c>).</item>
    /// <item>A page that is not published: <c>Success</c>, nothing written (Umbraco's <c>SuccessUnpublishAlready</c>).</item>
    /// </list>
    /// </summary>
    /// <returns>The page as stored now in <c>Entity</c>.</returns>
    Task<HandlerResult<Models.Content>> UnpublishContentAsync(UnpublishContentParameters parameters,
        CancellationToken cancellationToken = default);
}
