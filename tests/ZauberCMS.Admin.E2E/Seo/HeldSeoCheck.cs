using System.Collections.Concurrent;
using HtmlAgilityPack;
using ZauberCMS.Core.Seo.Models;

namespace ZauberCMS.Admin.E2E.Seo;

/// <summary>
/// A site's own SEO check, discovered from the test site's entry assembly as a site's would be (nothing registered):
/// for an address a test holds (<see cref="Hold"/>) it waits until the test lets it go, so the checks can be seen
/// running and stopped by keyboard (ZA-1218). It gives no result item, so no row of its own, and for every other
/// address it ends at once: no other test sees it.
/// </summary>
public sealed class HeldSeoCheck : ISeoCheck
{
    private static readonly ConcurrentDictionary<string, TaskCompletionSource> Held = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Holds the checks of <paramref name="url"/> (as the checker asks for it) until <see cref="Release"/>.</summary>
    public static void Hold(string url) =>
        Held[Key(url)] = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Lets the checks of <paramref name="url"/> end.</summary>
    public static void Release(string url)
    {
        if (Held.TryRemove(Key(url), out var gate))
        {
            gate.TrySetResult();
        }
    }

    public string Name => "Held check";

    public int SortOrder => int.MaxValue;

    public Task<SeoCheckResult> Check(string url, HtmlDocument document, ZauberCMS.Core.Content.Models.Content content) =>
        Check(url, document, content, CancellationToken.None);

    public async Task<SeoCheckResult> Check(string url, HtmlDocument document, ZauberCMS.Core.Content.Models.Content content,
        CancellationToken cancellationToken)
    {
        if (Held.TryGetValue(Key(url), out var gate))
        {
            await gate.Task.WaitAsync(cancellationToken);
        }

        return new SeoCheckResult(Name);
    }

    // The address as the checker gives it to its checks (an absolute URI's text)
    private static string Key(string url) => Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) ? uri.ToString() : url.Trim();
}
