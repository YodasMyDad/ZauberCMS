using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using System.Xml;
using System.Xml.Linq;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ZauberCMS.Core.Data;
using ZauberCMS.Components.Seo.Models;
using ZauberCMS.Core.Content;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Data.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Installer;
using ZauberCMS.Core.Seo.Models;
using ZauberCMS.Core.Settings;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Seo.Startup;

/// <summary>
/// Writes each sitemap set up in the admin to the web root at start-up, every six hours, when the Sitemaps page
/// changes one (<see cref="RequestRun"/>), and when the stored list's <c>DateUpdated</c> changes (another server,
/// D484), and removes the files it wrote that no sitemap names any more (a sitemap deleted or renamed, ZA-586).
/// A page restricted to members, on itself or under an ancestor, is left out (ZA-602), and so is one under a page
/// that is not published or is in the recycle bin, which the front end does not serve (ZA-960). It does not start on a
/// server where <c>Zauber:Jobs:SitemapGenerator</c> is false (Roadmap D61).
/// </summary>
/// <remarks>
/// The files it wrote are recorded per server and web root, in a <c>GlobalData</c> row of their own
/// (<see cref="FileRecordAliasPrefix"/>, Roadmap D451): the servers of a web farm each write their own web root, so a
/// record shared by all of them would be emptied by the first one that cleaned up, and the others would keep their
/// copy of the file. A file it did not write (a site's own, or one from before it kept the record) is never removed.
/// </remarks>
internal sealed class SitemapGeneratorService(ILogger<SitemapGeneratorService> logger, IWebHostEnvironment env,
    IServiceProvider serviceProvider, IOptions<ZauberSettings> options)
    : BackgroundService
{
    /// <summary>
    /// The start of the alias of a server's record of the sitemap files it wrote; the rest names the server and its
    /// web root (<see cref="FileRecordAlias"/>).
    /// </summary>
    internal const string FileRecordAliasPrefix = "SeoSitemapFiles:";

    // How long after a run the next one starts, unless a change of the sitemaps asks for one sooner
    private static readonly TimeSpan RunInterval = TimeSpan.FromHours(6);

    /// <summary>
    /// How often this server looks at the stored list's <c>DateUpdated</c> between runs (D484). A change made on
    /// another server is written within this long. Tests set it.
    /// </summary>
    internal TimeSpan ChangeCheckInterval { get; set; } = TimeSpan.FromMinutes(2);

    // When the stored list was last saved, as the last run read it. Null until a run has read it, and when there
    // is no row.
    private DateTime? _seenListUpdated;

    // The runs asked for: one waits at most, as every ask before it starts is answered by that run
    private readonly Channel<bool> _runRequests = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });

    /// <summary>
    /// Asks for a run on this server now: the Sitemaps page does, once a sitemap is added, changed or deleted, so its
    /// file is written or removed without waiting for the next six-hourly run (ZA-586). Nothing happens on a server
    /// where the generator is off. The other servers of a web farm notice the stored list's <c>DateUpdated</c> within
    /// <see cref="ChangeCheckInterval"/> (D484).
    /// </summary>
    internal void RequestRun() => _runRequests.Writer.TryWrite(true);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Jobs.SitemapGenerator)
        {
            logger.LogInformation("The sitemap generator is off on this server (Zauber:Jobs:SitemapGenerator)");
            return;
        }

        logger.LogInformation("Sitemap Generator Hosted Service is starting.");

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await GenerateSitemapAsync(stoppingToken);
                await WaitForNextRunAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("Sitemap Generator Hosted Service is stopping.");
        }
    }

    // Six hours, a run asked for, or the stored list saved since this server last read it (D484). A shutdown ends
    // the wait with its OperationCanceledException.
    private async Task WaitForNextRunAsync(CancellationToken stoppingToken)
    {
        var fullRunAt = DateTime.UtcNow + RunInterval;
        while (!stoppingToken.IsCancellationRequested)
        {
            var remaining = fullRunAt - DateTime.UtcNow;
            if (remaining <= TimeSpan.Zero)
            {
                return;
            }

            var slice = remaining < ChangeCheckInterval ? remaining : ChangeCheckInterval;
            // Disposed each slice: a using-declaration would keep every source until the six hours ended
            using (var interval = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken))
            {
                interval.CancelAfter(slice);
                try
                {
                    await _runRequests.Reader.ReadAsync(interval.Token);
                    return;
                }
                catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
                {
                    if (DateTime.UtcNow >= fullRunAt || await SitemapListChangedAsync(stoppingToken))
                    {
                        return;
                    }
                }
            }
        }
    }

    // One uncached read of the list's DateUpdated. A failure leaves the six-hourly run to try again.
    private async Task<bool> SitemapListChangedAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (!serviceProvider.GetRequiredService<InstallState>().IsDatabaseConfigured)
            {
                return false;
            }

            using var scope = serviceProvider.CreateScope();
            var dataService = scope.ServiceProvider.GetRequiredService<IDataService>();
            var updated = await SeoSitemapList.ListUpdatedAsync(dataService, cancellationToken);
            return updated != _seenListUpdated;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "The stored sitemap list was not checked");
            return false;
        }
    }

    // A shutdown stops a run that is under way (ZA-111): the file being written is left as it was
    private async Task GenerateSitemapAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (!serviceProvider.GetRequiredService<InstallState>().IsDatabaseConfigured)
            {
                // The installer has not been given a database yet; the next run is in six hours
                return;
            }

            using var scope = serviceProvider.CreateScope();
            var contentService = scope.ServiceProvider.GetRequiredService<IContentService>();
            var dataService = scope.ServiceProvider.GetRequiredService<IDataService>();

            // Firstly get the site map data, as it is stored: another server of a farm without Redis may have changed
            // it since this server cached it. The date is of that same row, so the next check does not miss it or
            // run again for it (D484).
            var read = await SeoSitemapList.ReadWithUpdatedAsync(dataService, cancellationToken);
            _seenListUpdated = read.Updated;
            if (read.Sitemaps == null)
            {
                // Taken for none, every file it wrote would go
                logger.LogWarning("The stored sitemaps could not be read: no sitemap file is written or removed");
                return;
            }

            var sitemapGlobalData = read.Sitemaps;
            // Pages a visitor may not see: a role on the page or on an ancestor (ZA-602), or a page above it that is
            // not live (ZA-960). One query each for the run.
            var leftOut = new LeftOut(await RestrictedContentIdsAsync(scope, cancellationToken),
                await NotLiveContentIdsAsync(scope, cancellationToken));

            var written = await ReadFileRecordAsync(dataService, cancellationToken);
            foreach (var seoSitemap in sitemapGlobalData)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    await WriteSitemapAsync(seoSitemap, written, leftOut, contentService, dataService, cancellationToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
                {
                    // One that fails (its file open elsewhere) leaves the others to be written and the clean-up to run
                    logger.LogError(ex, "Sitemap {Name} was not written", seoSitemap.Name);
                }
            }

            await RemoveUnnamedFilesAsync(dataService, written, sitemapGlobalData, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error generating sitemap.");
        }
    }

    // Writes one sitemap's file, recorded before its first write (D451)
    private async Task WriteSitemapAsync(SeoSitemap seoSitemap, HashSet<string> written, LeftOut leftOut,
        IContentService contentService, IDataService dataService, CancellationToken cancellationToken)
    {
        // Define your namespace for sitemap
        XNamespace ns = SitemapNamespace;

        // A name the admin's slug made (letters, digits, - and _); anything else, from a list other code wrote,
        // could name a file outside the web root, which is never written or removed here
        if (!IsPlainFileName(seoSitemap.FileName))
        {
            logger.LogWarning("Sitemap {Name} is not written: its file name {FileName} is not a plain file name",
                seoSitemap.Name, seoSitemap.FileName);
            return;
        }

        // Path to the sitemap file
        var sitemapPath = Path.Combine(env.WebRootPath, $"{seoSitemap.FileName}.xml");

        // Prepare a list to hold sitemap entries
        var sitemapEntries = new List<XElement>();

        var rootPage = await contentService.GetContent(seoSitemap.RootContentId);
        if (rootPage == null) return;

        // A root that sends visitors to another page is listed as that page. Guid.Empty means no redirect:
        // looking it up found nothing and the home page was left out (ZA-114).
        if (rootPage.InternalRedirectId is { } redirectId && redirectId != Guid.Empty)
        {
            rootPage = await contentService.GetContent(redirectId) ?? rootPage;
        }

        var seoProperties = new Dictionary<Guid, PropertyType?>();
        if (rootPage != null) await AddPageToSitemap(rootPage, sitemapEntries, seoSitemap, ns, contentService, seoProperties, leftOut, true);

        // Every page of the chosen types, a page of results at a time: one query stopped at 2000 (ZA-073).
        // A sitemap file holds at most 50,000 addresses.
        for (var pageIndex = 1; sitemapEntries.Count < MaxSitemapEntries; pageIndex++)
        {
            var contentItems = await contentService.QueryContentAsync(new QueryContentParameters
            {
                PageIndex = pageIndex,
                AmountPerPage = QueryPageSize,
                OrderBy = GetContentsOrderBy.DateCreated,
                WhereClause = content => seoSitemap.ContentTypeIds.Contains(content.ContentTypeId)
            }, cancellationToken);

            foreach (var content in contentItems.Items)
            {
                // Only allow if this item is under the root id
                if (content.Path.Contains(seoSitemap.RootContentId) && sitemapEntries.Count < MaxSitemapEntries)
                {
                    await AddPageToSitemap(content, sitemapEntries, seoSitemap, ns, contentService, seoProperties, leftOut);
                }
            }

            if (contentItems.IsLastPage)
            {
                break;
            }
        }

        if (sitemapEntries.Count >= MaxSitemapEntries)
        {
            logger.LogWarning("Sitemap {FileName} has reached {Max} addresses; the rest are left out",
                seoSitemap.FileName, MaxSitemapEntries);
        }

        // Create the sitemap XML document
        var sitemap = new XDocument(
            new XElement(ns + "urlset",
                sitemapEntries
            )
        );

        // Write the sitemap to the file
        // Create settings to include XML declaration
        var settings = new XmlWriterSettings
        {
            Indent = true,
            Async = true,
            Encoding = Encoding.UTF8,
            OmitXmlDeclaration = false // Ensure XML declaration is included
        };

        // Recorded before its first write, so a shutdown between the two never leaves a file it wrote unrecorded.
        // A file of that name it did not write (the site's own) is never written over; one from before the
        // record was kept is a sitemap (sitemaps.org's urlset), which it takes on
        var fileName = seoSitemap.FileName!;
        if (!written.Contains(fileName))
        {
            if (File.Exists(sitemapPath) && !IsSitemapFile(sitemapPath))
            {
                logger.LogWarning("Sitemap {Name} is not written: {FileName}.xml in the web root is not a " +
                                  "sitemap file", seoSitemap.Name, fileName);
                return;
            }

            written.Add(fileName);
            if (!await SaveFileRecordAsync(dataService, written, cancellationToken))
            {
                written.Remove(fileName);
                return;
            }
        }

        // Write the sitemap to the file with XML declaration
        // Written to a file of its own and then moved over the sitemap: a run that is stopped, or fails,
        // half-way leaves the previous sitemap as it was
        var temporaryPath = sitemapPath + ".tmp";
        try
        {
            await using (var writer = XmlWriter.Create(temporaryPath, settings))
            {
                await sitemap.SaveAsync(writer, cancellationToken);
            }

            await WhileInUseAsync(() => File.Move(temporaryPath, sitemapPath, overwrite: true), cancellationToken);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    // ZA-731: on Windows a file that is open (a crawler downloading the sitemap) cannot be replaced or removed until it
    // is closed, so the step is tried again for a few seconds before the run gives the file up until the next run
    private static async Task WhileInUseAsync(Action step, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                step();
                return;
            }
            catch (Exception ex) when ((ex is (IOException and not FileNotFoundException and not DirectoryNotFoundException)
                                           or UnauthorizedAccessException) && attempt < InUseAttempts)
            {
                await Task.Delay(InUseRetryDelay, cancellationToken);
            }
        }
    }

    private const int InUseAttempts = 20;
    private static readonly TimeSpan InUseRetryDelay = TimeSpan.FromMilliseconds(250);

    /// <summary>
    /// Removes the files this server wrote that no sitemap names any more (deleted or renamed, ZA-586), and takes them
    /// out of its record. The names are checked against the list as it is stored just before, so a sitemap added on
    /// another server since this run read the list keeps the file that server wrote (a web root the servers share).
    /// </summary>
    private async Task RemoveUnnamedFilesAsync(IDataService dataService, HashSet<string> written,
        List<SeoSitemap> sitemaps, CancellationToken cancellationToken)
    {
        var unnamed = written.Except(sitemaps.Select(s => s.FileName).OfType<string>(), StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (unnamed.Count == 0)
        {
            return;
        }

        if (await SeoSitemapList.ReadAsync(dataService, cancellationToken) is not { } now)
        {
            return;
        }

        var namedNow = now.Select(s => s.FileName).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        var removed = false;
        foreach (var fileName in unnamed.Where(name => !namedNow.Contains(name)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (IsPlainFileName(fileName))
            {
                try
                {
                    // A file already gone (removed by hand, or by another server on a shared web root) is no error
                    var path = Path.Combine(env.WebRootPath, $"{fileName}.xml");
                    await WhileInUseAsync(() => File.Delete(path), cancellationToken);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // Kept in the record, so the next run tries again
                    logger.LogWarning(ex, "The sitemap file {FileName}.xml, which no sitemap names, could not be removed",
                        fileName);
                    continue;
                }

                logger.LogInformation("Removed the sitemap file {FileName}.xml: no sitemap names it any more", fileName);
            }

            written.Remove(fileName);
            removed = true;
        }

        if (removed)
        {
            await SaveFileRecordAsync(dataService, written, cancellationToken);
        }
    }

    /// <summary>
    /// The alias of a server's record: <see cref="FileRecordAliasPrefix"/>, the machine's name and a hash of the web
    /// root, so two sites on one machine, or two web roots of one site, keep their own.
    /// </summary>
    internal static string FileRecordAlias(string machineName, string webRootPath) =>
        FileRecordAliasPrefix + machineName + ":" +
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(webRootPath))))[..16];

    private string OwnFileRecordAlias => FileRecordAlias(Environment.MachineName, env.WebRootPath);

    private async Task<HashSet<string>> ReadFileRecordAsync(IDataService dataService,
        CancellationToken cancellationToken)
    {
        var record = await dataService.GetGlobalDataAsync(
            new GetGlobalDataParameters { Alias = OwnFileRecordAlias, Cached = false }, cancellationToken);
        return new HashSet<string>(record?.GetValue<List<string>>() ?? [], StringComparer.OrdinalIgnoreCase);
    }

    private async Task<bool> SaveFileRecordAsync(IDataService dataService, HashSet<string> written,
        CancellationToken cancellationToken)
    {
        var saved = await dataService.SaveGlobalDataAsync(new SaveGlobalDataParameters
        {
            Alias = OwnFileRecordAlias,
            Data = JsonSerializer.Serialize(written.Order(StringComparer.OrdinalIgnoreCase).ToList())
        }, cancellationToken);
        if (!saved.Success)
        {
            logger.LogWarning("The record of the sitemap files written was not saved: {Messages}",
                string.Join("; ", saved.Messages.Select(m => m.Message)));
        }

        return saved.Success;
    }

    /// <summary>Whether the file is a sitemap (a sitemaps.org <c>urlset</c>): one written before the record was kept.</summary>
    internal static bool IsSitemapFile(string path)
    {
        try
        {
            using var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
            return reader.MoveToContent() == XmlNodeType.Element && reader.LocalName == "urlset" &&
                   reader.NamespaceURI == SitemapNamespace;
        }
        catch (Exception ex) when (ex is XmlException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private const string SitemapNamespace = "http://www.sitemaps.org/schemas/sitemap/0.9";

    /// <summary>A name of letters, digits, hyphens and underscores only: a file in the web root itself.</summary>
    internal static bool IsPlainFileName(string? fileName) =>
        !string.IsNullOrEmpty(fileName) && fileName.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    /// <summary>The most addresses one sitemap file may hold (sitemaps.org).</summary>
    private const int MaxSitemapEntries = 50_000;

    private const int QueryPageSize = 500;

    private static async Task<PropertyType?> FindSeoPropertyAsync(Content content, IContentService contentService,
        Dictionary<Guid, PropertyType?> seoProperties)
    {
        if (content.ContentType == null) return null;
        // Once per content type and run: the compositions were looked up again for every page
        if (seoProperties.TryGetValue(content.ContentType.Id, out var known)) return known;
        var found = await FindSeoPropertyOfTypeAsync(content.ContentType, contentService);
        seoProperties[content.ContentType.Id] = found;
        return found;
    }

    private static async Task<PropertyType?> FindSeoPropertyOfTypeAsync(ContentType contentType,
        IContentService contentService)
    {

        // Check main ContentType first
        var seoProperty = contentType.ContentProperties
            .FirstOrDefault(x => x.Component == "ZauberCMS.Components.Editors.SeoProperty");

        if (seoProperty != null) return seoProperty;

        // Then its compositions', by the one rule (ContentTypeCompositions, COMP-8)
        var compositionIds = ContentTypeCompositions.CompositionIdsOf(contentType).ToList();
        if (compositionIds.Count > 0)
        {
            var compositions = await contentService.QueryContentTypesAsync(new QueryContentTypesParameters
            {
                Ids = compositionIds, OnlyCompositions = true, IncludeElementTypes = true,
                AmountPerPage = compositionIds.Count
            });
            seoProperty = ContentTypeCompositions.PropertiesOf(contentType, compositions.Items)
                .FirstOrDefault(x => x.Component == "ZauberCMS.Components.Editors.SeoProperty");
        }

        return seoProperty;
    }

    /// <summary>
    /// Content ids that have a role (public access). A page is members-only when its own id is here or an ancestor's
    /// is, the same pages the front end refuses: roles set on a page are copied onto the pages below it, and a page
    /// made later still has the ancestor in its path (ZA-602).
    /// </summary>
    private static async Task<HashSet<Guid>> RestrictedContentIdsAsync(IServiceScope scope,
        CancellationToken cancellationToken)
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var ids = await dbContext.ContentRoles.AsNoTracking().Select(role => role.ContentId).Distinct()
            .ToListAsync(cancellationToken);
        return ids.ToHashSet();
    }

    /// <summary>
    /// Pages that are not published or are in the recycle bin: a page with one of them above it is not served, so it
    /// is not a public address (ZA-960, RV-265), by the URL lookup's rule (a page above that is not stored is not
    /// counted). The pages a sitemap lists are published and out of the bin already.
    /// </summary>
    private static async Task<HashSet<Guid>> NotLiveContentIdsAsync(IServiceScope scope,
        CancellationToken cancellationToken)
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var ids = await dbContext.Contents.AsNoTracking()
            .Where(c => !c.IsNestedContent && (!c.Published || c.Deleted))
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);
        return ids.ToHashSet();
    }

    /// <summary>What a run leaves out: pages with a role (<see cref="RestrictedContentIdsAsync"/>) and pages that are
    /// not live (<see cref="NotLiveContentIdsAsync"/>), each also for the pages under it.</summary>
    private sealed record LeftOut(HashSet<Guid> Restricted, HashSet<Guid> NotLive);

    private static bool IsMembersOnly(Content content, HashSet<Guid> restricted) =>
        restricted.Contains(content.Id) || content.Path.Any(restricted.Contains);

    // The pages above it: its path without itself, and its parent even when a stored path is out of date (the URL
    // lookup's ContentPublishRules.AncestorIds)
    private static bool IsUnderNotLive(Content content, HashSet<Guid> notLive) =>
        notLive.Count > 0 &&
        ((content.ParentId is { } parentId && notLive.Contains(parentId)) ||
         content.Path.Exists(id => id != content.Id && notLive.Contains(id)));

    private static async Task AddPageToSitemap(Content content, List<XElement> sitemapEntries, SeoSitemap seoSitemap,
        XNamespace ns, IContentService contentService, Dictionary<Guid, PropertyType?> seoProperties,
        LeftOut leftOut, bool isRootItem = false)
    {
        // A page restricted to members is not a public address (ZA-602), nor one under a page that is not live: the
        // front end doesn't serve it (ZA-960)
        if (IsMembersOnly(content, leftOut.Restricted) || IsUnderNotLive(content, leftOut.NotLive))
        {
            return;
        }

        // Finally, need to see if this is using the SEO property and whether they
        // have ticked noindex or remove from sitemap
        var allowInSitemap = true;
        var seoProperty = await FindSeoPropertyAsync(content, contentService, seoProperties);

        Meta? metaData = null;
        if (seoProperty != null)
        {
            // We have an SEO property
            metaData = content.GetValue<Meta>(seoProperty.Alias ?? "meh");
            if (metaData is { ExcludeFromSitemap: true } or { HideFromSearchEngines: true })
            {
                allowInSitemap = false;
            }
        }

        if (allowInSitemap)
        {
            var fullUrl = isRootItem ? seoSitemap.Domain : $"{seoSitemap.Domain}/{content.Url}";
            // Add content data to the sitemap list
            sitemapEntries.Add(new XElement(ns + "url",
                new XElement(ns + "loc", fullUrl),
                // Stored in UTC: "zzz" printed the server's own offset after a UTC time
                new XElement(ns + "lastmod", content.DateUpdated.ToString("yyyy-MM-ddTHH:mm:ss'Z'", CultureInfo.InvariantCulture)),
                new XElement(ns + "changefreq", metaData != null ? metaData.ChangeFrequency.ToString().ToLowerInvariant() : "weekly"),
                // The sitemap format wants 0.5, never the server culture's 0,5
                new XElement(ns + "priority", metaData != null ? metaData.Priority.ToString(CultureInfo.InvariantCulture) : "0.5")
            ));
        }
    }
}
