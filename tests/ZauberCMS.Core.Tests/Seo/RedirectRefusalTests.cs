using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Seo.Interfaces;
using ZauberCMS.Core.Seo.Models;
using ZauberCMS.Core.Seo.Parameters;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Seo;

/// <summary>
/// ZA-420: a redirect the SEO service refused (one that would loop) closed its panel, the edits gone, with the reason
/// in a notification. The panel saves it itself now and shows the reason under its box: each refusal names its field.
/// </summary>
public class RedirectRefusalTests : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync();

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task ZA420_each_reason_a_redirect_is_refused_for_names_its_field()
    {
        var first = await SaveAsync(new SeoRedirect { FromUrl = "/a", ToUrl = "/b" });
        Assert.True(first.Success, TestSite.Describe(first.Messages));

        var loop = await SaveAsync(new SeoRedirect { FromUrl = "/b", ToUrl = "/a" });
        var badTarget = await SaveAsync(new SeoRedirect { FromUrl = "/c", ToUrl = "javascript:alert(1)" });
        var badSource = await SaveAsync(new SeoRedirect { FromUrl = "no-slash", ToUrl = "/d" });

        Assert.Equal(nameof(SeoRedirect.ToUrl), Assert.Single(loop.Messages).Field);
        Assert.Equal(nameof(SeoRedirect.ToUrl), Assert.Single(badTarget.Messages).Field);
        Assert.Equal(nameof(SeoRedirect.FromUrl), Assert.Single(badSource.Messages).Field);
    }

    private async Task<HandlerResult<SeoRedirect>> SaveAsync(SeoRedirect redirect)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ISeoService>()
            .SaveRedirectAsync(new SaveRedirectParameters { Redirect = redirect }, Ct);
    }
}
