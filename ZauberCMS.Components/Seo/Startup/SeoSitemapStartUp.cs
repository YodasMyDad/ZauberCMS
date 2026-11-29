using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Plugins.Interfaces;

namespace ZauberCMS.Components.Seo.Startup;

internal sealed class SeoSitemapStartUp : IStartupPlugin
{
    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        // Register the sitemap generator as a hosted service, the one instance the Sitemaps page asks for a run (ZA-586)
        services.AddSingleton<SitemapGeneratorService>();
        services.AddHostedService(provider => provider.GetRequiredService<SitemapGeneratorService>());
    }
}
