using Microsoft.EntityFrameworkCore;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// ZA-435: with <c>Zauber:EnablePathUrls</c> a new page's URL is its ancestors' segments and its own, below the root.
/// Each ancestor's whole URL was joined again, so root → a → b → c got "a/a/b/c", doubling per level until the
/// URL no longer fitted its column.
/// </summary>
public class PathUrlTests : IAsyncLifetime
{
    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync(new Dictionary<string, string?>
    {
        ["Zauber:EnablePathUrls"] = "true"
    });

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task ZA435_a_page_s_url_is_each_ancestor_s_segment_once_below_the_root()
    {
        var type = await _site.CreateContentTypeAsync("za435Page");
        var root = await _site.CreateContentAsync(type, "Website");
        var a = await _site.CreateContentAsync(type, "Alpha", root.Id);
        var b = await _site.CreateContentAsync(type, "Beta", a.Id);
        var c = await _site.CreateContentAsync(type, "Gamma", b.Id);

        var urls = await _site.QueryDatabaseAsync(db => db.Contents.AsNoTracking()
            .Where(x => x.Id == a.Id || x.Id == b.Id || x.Id == c.Id)
            .ToDictionaryAsync(x => x.Id, x => x.Url, TestContext.Current.CancellationToken));

        Assert.Equal("alpha", urls[a.Id]);
        Assert.Equal("alpha/beta", urls[b.Id]);
        Assert.Equal("alpha/beta/gamma", urls[c.Id]);
    }
}
