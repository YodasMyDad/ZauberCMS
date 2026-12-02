using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Mapping;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Services;
using ZauberCMS.Core.Shared.Validation;
using ZauberCMS.Core.Shared.Validation.Interfaces;

namespace ZauberCMS.Core.Content.Services;

/// <summary>
/// The default <see cref="IContentPublishingService"/> (Roadmap R3.13, SB2; RV-143–RV-145). It publishes each page
/// as the tree's Publish does (R2.7): the page loaded with its saved draft over it, checked by every discovered
/// <see cref="IValidate{T}"/> of content, then saved published through <see cref="IContentService.SaveContentAsync"/>,
/// which keeps the parent rule (R3.6), runs the save hooks and writes one audit row and one version for it. Unpublish
/// (ZA-902, RV-235) changes the stored row's published state alone, in one <c>SaveChangesAndLog</c> with its audit row.
/// </summary>
public class ContentPublishingService(
    IServiceScopeFactory serviceScopeFactory,
    IContentService contentService,
    ExtensionManager extensionManager,
    ICacheService cacheService,
    ICurrentUserAccessor currentUserAccessor,
    ILogger<ContentPublishingService> logger,
    IStringLocalizer<ZauberText> text)
    : IContentPublishingService
{
    /// <summary>How a page of the run ended, for the pages under it.</summary>
    private enum Outcome
    {
        Published,
        NotPublished,
        Skipped
    }

    /// <summary>What the run needs of a page before it publishes it.</summary>
    private sealed record BranchPage(Guid Id, Guid? ParentId, string? Name, int SortOrder, bool Published, bool HasDraft);

    /// <inheritdoc />
    public async Task<HandlerResult<PublishWithDescendantsResult>> PublishContentWithDescendantsAsync(
        PublishContentWithDescendantsParameters parameters, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var summary = new PublishWithDescendantsResult();
        var handlerResult = new HandlerResult<PublishWithDescendantsResult> { Entity = summary };

        List<BranchPage> branch;
        using (var scope = serviceScopeFactory.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
            var top = await dbContext.Contents.AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == parameters.ContentId && !c.IsNestedContent, cancellationToken);
            if (top == null)
            {
                handlerResult.AddMessage(text["content_notFound"], ResultMessageType.Error);
                return handlerResult;
            }

            // Recycled pages are never published (AGENTS.md rule 4), as Umbraco refuses a trashed document
            string? refusal = null;
            if (top.Deleted)
            {
                refusal = text["content_publishRefusedInRecycleBin", top.Name ?? string.Empty];
            }
            else if (await ContentPublishRules.FindUnpublishedAncestorAsync(dbContext, top.Id, top.ParentId, top.Path,
                         cancellationToken) is { } blocking)
            {
                // The top page can't be published, so nothing is (c19-d), as Umbraco's PublishBranch stops when its
                // root fails, whatever the pages under it are
                refusal = ContentPublishRules.RefusalMessage(text, top.Name, blocking);
            }

            if (refusal != null)
            {
                summary.Total = 1;
                summary.NotPublished.Add(new PublishWithDescendantsPage
                {
                    ContentId = top.Id, Name = top.Name, Reason = refusal
                });
                handlerResult.AddMessage(refusal, ResultMessageType.Error);
                return handlerResult;
            }

            branch = await LoadBranchAsync(dbContext,
                new BranchPage(top.Id, top.ParentId, top.Name, top.SortOrder, top.Published,
                    top.UnpublishedContentId != null), cancellationToken);
        }

        summary.Total = branch.Count;
        var outcomes = new Dictionary<Guid, Outcome>();
        // Whether each page handled so far is live now: the reason given to the pages under one that failed
        var liveNow = new Dictionary<Guid, bool>();
        List<IValidate<Models.Content>>? validators = null;
        for (var i = 0; i < branch.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var page = branch[i];
            var isTop = i == 0;
            parameters.Progress?.Report(new PublishWithDescendantsProgress
            {
                Current = i + 1, Total = branch.Count, ContentId = page.Id, Name = page.Name
            });

            if (!isTop && outcomes[page.ParentId!.Value] != Outcome.Published)
            {
                // Under a page left out or not published, it is left as it is, as Umbraco cuts that branch
                // (ContentService.PublishBranch: "if parent is excluded, exclude child too")
                var parentOutcome = outcomes[page.ParentId.Value];
                outcomes[page.Id] = parentOutcome;
                liveNow[page.Id] = page.Published;
                if (parentOutcome == Outcome.Skipped)
                {
                    summary.Skipped.Add(new PublishWithDescendantsPage { ContentId = page.Id, Name = page.Name });
                }
                else
                {
                    summary.NotPublished.Add(new PublishWithDescendantsPage
                    {
                        ContentId = page.Id,
                        Name = page.Name,
                        Reason = liveNow[page.ParentId.Value]
                            ? text["content_publishSkippedAncestorNotPublished"]
                            : text["content_publishSkippedParentNotPublished"]
                    });
                }

                continue;
            }

            if (page.Published && !page.HasDraft)
            {
                // Live as saved: nothing to publish (Umbraco's SuccessPublishAlready)
                outcomes[page.Id] = Outcome.Published;
                liveNow[page.Id] = true;
                summary.AlreadyPublished.Add(new PublishWithDescendantsPage { ContentId = page.Id, Name = page.Name });
                continue;
            }

            if (!page.Published && !isTop && !parameters.IncludeUnpublished)
            {
                outcomes[page.Id] = Outcome.Skipped;
                liveNow[page.Id] = false;
                summary.Skipped.Add(new PublishWithDescendantsPage { ContentId = page.Id, Name = page.Name });
                continue;
            }

            // The validators are made once for the run, as the admin's ValidateService makes them once
            validators ??= extensionManager.GetInstances<IValidate<Models.Content>>(true).Values.ToList();
            var reason = await PublishPageAsync(page, validators, cancellationToken);
            if (reason == null)
            {
                outcomes[page.Id] = Outcome.Published;
                liveNow[page.Id] = true;
                summary.Published.Add(new PublishWithDescendantsPage { ContentId = page.Id, Name = page.Name });
                continue;
            }

            outcomes[page.Id] = Outcome.NotPublished;
            liveNow[page.Id] = page.Published;
            summary.NotPublished.Add(new PublishWithDescendantsPage
            {
                ContentId = page.Id, Name = page.Name, Reason = reason
            });
            if (isTop)
            {
                // The top page failed, so nothing is published (Umbraco: "deal with the branch root - if it fails,
                // abort"); the pages under it are not part of the summary
                summary.Total = 1;
                handlerResult.AddMessage(reason, ResultMessageType.Error);
                return handlerResult;
            }
        }

        handlerResult.Success = true;
        return handlerResult;
    }

    /// <inheritdoc />
    public async Task<HandlerResult<Models.Content>> UnpublishContentAsync(UnpublishContentParameters parameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var handlerResult = new HandlerResult<Models.Content>();
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();

        // The page as stored, loaded as a save loads it so a save hook sees all of it; a block or a page in the
        // recycle bin is not one (AGENTS.md rule 4)
        var content = await dbContext.Contents
            .Include(x => x.PropertyData)
            .Include(x => x.ContentRoles).ThenInclude(x => x.Role)
            .FirstOrDefaultAsync(x => x.Id == parameters.ContentId && !x.Deleted && !x.IsNestedContent,
                cancellationToken);
        if (content == null)
        {
            handlerResult.AddMessage(text["content_notFound"], ResultMessageType.Error);
            return handlerResult;
        }

        if (!content.Published)
        {
            // Already off the site: nothing to write (Umbraco's SuccessUnpublishAlready)
            handlerResult.Success = true;
            handlerResult.Entity = content;
            return handlerResult;
        }

        // Its published state alone: its values, its saved draft (still a draft over it, as Umbraco keeps the edited
        // version current), its blocks and its tag links stay as stored, so no version is made
        var user = await currentUserAccessor.GetUserAsync(cancellationToken);
        content.Published = false;
        content.LastUpdatedById = user?.Id;
        content.DateUpdated = DateTime.UtcNow;
        // In the same change, so a vetoed or failed unpublish leaves no row (rule 5)
        user.StageAudit(content, content.Name, AuditExtensions.AuditAction.Unpublish, dbContext);

        // The transaction holds a second save an after-save hook asks for, as a content save's does
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var saved = await dbContext.SaveChangesAndLog(content, handlerResult, cacheService, extensionManager,
                cancellationToken);
            if (saved.Success)
            {
                await transaction.CommitAsync(cancellationToken);
                // Again after the commit: SaveChangesAndLog cleared before it, and a read in between cached the old row
                cacheService.ClearCachedItemsWithPrefix(nameof(Models.Content));
            }
            else
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            return saved;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    /// <summary>
    /// The top page and every page under it, parents before children and siblings by sort order (depth first, the
    /// tree's order). A page in the recycle bin is left out with everything under it; blocks are not pages.
    /// </summary>
    private static async Task<List<BranchPage>> LoadBranchAsync(IZauberDbContext dbContext, BranchPage top,
        CancellationToken cancellationToken)
    {
        var childrenOf = new Dictionary<Guid, List<BranchPage>>();
        var seen = new HashSet<Guid> { top.Id };
        var level = new List<Guid> { top.Id };
        while (level.Count > 0)
        {
            var parentIds = level;
            var children = await dbContext.Contents.AsNoTracking()
                .Where(c => c.ParentId != null && parentIds.Contains(c.ParentId.Value) && !c.Deleted &&
                            !c.IsNestedContent)
                .Select(c => new BranchPage(c.Id, c.ParentId, c.Name, c.SortOrder, c.Published,
                    c.UnpublishedContentId != null))
                .ToListAsync(cancellationToken);

            level = [];
            foreach (var child in children.Where(c => seen.Add(c.Id)))
            {
                if (!childrenOf.TryGetValue(child.ParentId!.Value, out var list))
                {
                    childrenOf[child.ParentId.Value] = list = [];
                }

                list.Add(child);
                level.Add(child.Id);
            }
        }

        var branch = new List<BranchPage>();
        var stack = new Stack<BranchPage>();
        stack.Push(top);
        while (stack.Count > 0)
        {
            var page = stack.Pop();
            branch.Add(page);
            if (childrenOf.TryGetValue(page.Id, out var children))
            {
                foreach (var child in children.OrderByDescending(c => c.SortOrder).ThenByDescending(c => c.Id))
                {
                    stack.Push(child);
                }
            }
        }

        return branch;
    }

    /// <summary>
    /// Publishes one page's saved version; null when it was published, else why not (in the reader's language).
    /// </summary>
    private async Task<string?> PublishPageAsync(BranchPage page, List<IValidate<Models.Content>> validators,
        CancellationToken cancellationToken)
    {
        try
        {
            var content = await contentService.GetContentAsync(new GetContentParameters
            {
                Id = page.Id, IncludeUnpublished = true, IncludeUnpublishedContent = true, Cached = false
            }, cancellationToken);
            if (content == null || content.Deleted || content.IsNestedContent)
            {
                return text["content_notFound"];
            }

            if (content.UnpublishedContent != null)
            {
                // The saved draft's values, as the editor shows and saves them; tree position, language and dates
                // stay the live ones (ZA-047), as the tree's Publish loads a page
                content.UnpublishedContent.JsonContent.MapDraftTo(content);
                content.PropertyData = content.UnpublishedContent.JsonContent.PropertyData;
                content.InvalidateContentValuesCache();
            }

            content.Published = true;
            var problems = new List<string>();
            foreach (var validator in validators)
            {
                problems.AddRange((await validator.Validate(content)).AllMessages);
            }

            if (problems.Count > 0)
            {
                return string.Join(" ", problems.Distinct());
            }

            // Its blocks too, every one its values reach, as the editor's save checks them (UI redesign R4.18)
            var saved = await contentService.SaveContentAsync(new SaveContentParameters
            {
                Content = content, ValidateBlocks = true
            }, cancellationToken);
            if (saved.Success)
            {
                return null;
            }

            if (saved.Messages.Exists(m => m.MessageType == ResultMessageType.Error &&
                                           ValidationFields.TryParseBlockPropertyValue(m.Field, out _, out _)))
            {
                // A block's problem names no field this summary can show: where to fix it, in one sentence
                return text["content_blockProblemsOnPage"];
            }

            var errors = saved.Messages.Where(m => m.MessageType == ResultMessageType.Error).Select(m => m.Message)
                .ToList();
            return string.Join(" ", errors.Count > 0 ? errors : saved.Messages.Select(m => m.Message));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            // One page that throws (a validator of a site's own, the database) does not stop the run: it is not
            // published, with the pages under it, and the summary says so
            logger.LogError(ex, "Publish with descendants: page {ContentId} ({Name}) could not be published",
                page.Id, page.Name);
            return text["content_publishFailed"];
        }
    }
}
