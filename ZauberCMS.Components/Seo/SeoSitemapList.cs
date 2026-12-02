using System.Text.Json;
using Microsoft.Extensions.Localization;
using ZauberCMS.Components.Seo.Models;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Data.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Seo;

/// <summary>
/// The site's sitemaps (<c>GlobalData</c> <see cref="SeoConstants.SeoSitemapName"/>), changed one sitemap at a time
/// (ZA-587, Roadmap D452). The Sitemaps page saved the whole list as it had loaded it, so a second admin's save wrote
/// back a list without the first one's change. Each change here reads the stored list, applies itself to it and saves
/// it, as Umbraco saves each item on its own: two admins' changes to different sitemaps both stay, and the later of
/// two changes to the same sitemap wins. A change that no longer fits what is stored (the sitemap was deleted, or
/// its root page or file name was taken meanwhile) is refused with a message. The changes of one server take turns.
/// </summary>
internal static class SeoSitemapList
{
    // One change at a time on this server, so a read and its save are never split by another change
    private static readonly SemaphoreSlim OneChangeAtATime = new(1, 1);

    /// <summary>
    /// A sitemap's file name (without <c>.xml</c>) from its name: the slug, lower case, spaces as hyphens, only
    /// letters, digits, hyphens and underscores.
    /// </summary>
    internal static string FileNameOf(string? name) => new SlugHelper().GenerateSlug(name);

    /// <summary>
    /// Why a sitemap may not have <paramref name="name"/>, in the admin's language; null when it may. Its file is named
    /// after it, so the name needs a letter or digit of a-z or 0-9 (the slug drops other scripts), and two names that
    /// make one file name wrote one file, each over the other's: <paramref name="takenFileNames"/> are the other
    /// sitemaps'.
    /// </summary>
    internal static string? NameRefusal(IStringLocalizer<ZauberText> text, string? name,
        IEnumerable<string?> takenFileNames)
    {
        var fileName = FileNameOf(name);
        if (!fileName.Any(char.IsAsciiLetterOrDigit))
        {
            return text["seo_sitemapNameNoFileName"].Value;
        }

        return takenFileNames.Contains(fileName, StringComparer.OrdinalIgnoreCase)
            ? text["seo_sitemapFileNameTaken", fileName].Value
            : null;
    }

    /// <summary>The stored list and when it was last saved, from one uncached read (D484).</summary>
    internal readonly record struct SitemapRead(List<SeoSitemap>? Sitemaps, DateTime? Updated);

    /// <summary>
    /// The stored sitemaps, as they are now in the database (never a server's cached copy), one a website root
    /// (<see cref="OnePerRoot"/>): empty when there are none, null when the stored value cannot be read (so neither a
    /// change nor the generator takes it for none).
    /// </summary>
    internal static async Task<List<SeoSitemap>?> ReadAsync(IDataService dataService,
        CancellationToken cancellationToken = default) =>
        (await ReadWithUpdatedAsync(dataService, cancellationToken)).Sitemaps;

    /// <summary>As <see cref="ReadAsync"/>, with the row's <c>DateUpdated</c> (null when there is no row).</summary>
    internal static async Task<SitemapRead> ReadWithUpdatedAsync(IDataService dataService,
        CancellationToken cancellationToken = default)
    {
        var stored = await dataService.GetGlobalDataAsync(new GetGlobalDataParameters
        {
            Alias = SeoConstants.SeoSitemapName, Cached = false
        }, cancellationToken);
        var updated = stored == null ? (DateTime?)null : stored.DateUpdated;
        if (string.IsNullOrWhiteSpace(stored?.Data))
        {
            return new SitemapRead([], updated);
        }

        try
        {
            return new SitemapRead(OnePerRoot(JsonSerializer.Deserialize<List<SeoSitemap>>(stored.Data) ?? []), updated);
        }
        catch (JsonException)
        {
            return new SitemapRead(null, updated);
        }
    }

    /// <summary>
    /// The stored sitemaps with one for each website root, the first stored (ZA-1216): a site has a sitemap a root at
    /// most, and a released version could save a second with a root the first had (ZA-427), which no page could show or
    /// delete. A repeat is left out of every read (the Sitemaps page, each change, the generator), so the next change
    /// saves the list without it and its file is no longer written.
    /// </summary>
    internal static List<SeoSitemap> OnePerRoot(List<SeoSitemap> sitemaps) =>
        sitemaps.OfType<SeoSitemap>().DistinctBy(sitemap => sitemap.RootContentId).ToList();

    /// <summary>
    /// When the stored list was last saved, from one uncached read of its row, or null when there is no row.
    /// The generator's check between runs (D484): it does not read the list.
    /// </summary>
    internal static async Task<DateTime?> ListUpdatedAsync(IDataService dataService,
        CancellationToken cancellationToken = default)
    {
        var stored = await dataService.GetGlobalDataAsync(new GetGlobalDataParameters
        {
            Alias = SeoConstants.SeoSitemapName, Cached = false
        }, cancellationToken);
        return stored == null ? null : stored.DateUpdated;
    }

    /// <summary>Adds <paramref name="sitemap"/>; refused when a stored sitemap has its root page or its file.</summary>
    internal static Task<HandlerResult<List<SeoSitemap>>> AddAsync(IDataService dataService,
        IStringLocalizer<ZauberText> text, SeoSitemap sitemap, CancellationToken cancellationToken = default) =>
        ChangeAsync(dataService, text, sitemap, list =>
        {
            if (list.Exists(x => x.RootContentId == sitemap.RootContentId))
            {
                return new ResultMessage(text["seo_sitemapContentExists"], ResultMessageType.Error);
            }

            list.Add(Stored(sitemap));
            return null;
        }, cancellationToken);

    /// <summary>
    /// Replaces the stored sitemap <paramref name="opened"/> (found by the root page it had when it was opened) with
    /// <paramref name="sitemap"/>; refused when that sitemap was deleted meanwhile, or another one has the new root or
    /// file.
    /// </summary>
    internal static Task<HandlerResult<List<SeoSitemap>>> ReplaceAsync(IDataService dataService,
        IStringLocalizer<ZauberText> text, SeoSitemap opened, SeoSitemap sitemap,
        CancellationToken cancellationToken = default) =>
        ChangeAsync(dataService, text, sitemap, list =>
        {
            var rootContentId = opened.RootContentId;
            var index = list.FindIndex(x => x.RootContentId == rootContentId);
            if (index < 0)
            {
                // Named as the list showed it, not as the panel renamed it
                return new ResultMessage(text["seo_sitemapDeletedMeanwhile", opened.Name ?? string.Empty],
                    ResultMessageType.Error);
            }

            if (list.Exists(x => x.RootContentId == sitemap.RootContentId && x.RootContentId != rootContentId))
            {
                return new ResultMessage(text["seo_sitemapContentExists"], ResultMessageType.Error);
            }

            list[index] = Stored(sitemap);
            return null;
        }, cancellationToken);

    /// <summary>Deletes the stored sitemap for <paramref name="rootContentId"/>; one already gone is not an error.</summary>
    internal static Task<HandlerResult<List<SeoSitemap>>> DeleteAsync(IDataService dataService,
        IStringLocalizer<ZauberText> text, Guid rootContentId, CancellationToken cancellationToken = default) =>
        ChangeAsync(dataService, text, null, list =>
        {
            list.RemoveAll(x => x.RootContentId == rootContentId);
            return null;
        }, cancellationToken);

    private static async Task<HandlerResult<List<SeoSitemap>>> ChangeAsync(IDataService dataService,
        IStringLocalizer<ZauberText> text, SeoSitemap? changed, Func<List<SeoSitemap>, ResultMessage?> change,
        CancellationToken cancellationToken)
    {
        var result = new HandlerResult<List<SeoSitemap>>();
        await OneChangeAtATime.WaitAsync(cancellationToken);
        try
        {
            if (await ReadAsync(dataService, cancellationToken) is not { } list)
            {
                // Saving over it would lose every sitemap in it
                result.AddMessage(text["seo_sitemapsUnreadable"], ResultMessageType.Error);
                return result;
            }

            if (changed != null)
            {
                changed.FileName = FileNameOf(changed.Name);
                if (NameRefusal(text, changed.Name, []) is { } noFileName)
                {
                    result.AddMessage(noFileName, ResultMessageType.Error, nameof(SeoSitemap.Name));
                    return result;
                }
            }

            if (change(list) is { } refused)
            {
                result.Messages.Add(refused);
                return result;
            }

            // Its file is named after it: two sitemaps with one name wrote one file, each over the other's
            if (changed != null &&
                list.Count(x => string.Equals(x.FileName, changed.FileName, StringComparison.OrdinalIgnoreCase)) > 1)
            {
                result.AddMessage(text["seo_sitemapFileNameTaken", changed.FileName!], ResultMessageType.Error,
                    nameof(SeoSitemap.Name));
                return result;
            }

            // Each as Stored keeps it: a list saved before kept a copy of every root page
            list = list.ConvertAll(Stored);
            var saved = await dataService.SaveGlobalDataAsync(new SaveGlobalDataParameters
            {
                Alias = SeoConstants.SeoSitemapName, Data = JsonSerializer.Serialize(list)
            }, cancellationToken);
            result.Success = saved.Success;
            result.Messages.AddRange(saved.Messages);
            if (saved.Success)
            {
                result.Entity = list;
            }

            return result;
        }
        finally
        {
            OneChangeAtATime.Release();
        }
    }

    // What is stored of a sitemap: its settings, not a copy of its root page (the page loaded it for the list, and
    // the whole page went into the stored list with it)
    private static SeoSitemap Stored(SeoSitemap sitemap) => new()
    {
        Name = sitemap.Name,
        Domain = sitemap.Domain,
        FileName = sitemap.FileName,
        RootContentId = sitemap.RootContentId,
        ContentTypeIds = [.. sitemap.ContentTypeIds]
    };
}
