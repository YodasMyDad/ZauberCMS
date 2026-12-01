using Microsoft.AspNetCore.Http;

namespace ZauberCMS.Components.Admin.ContentSection.Preview;

/// <summary>
/// The response headers of the preview's two pages (UI redesign R3.12): a draft is never stored by the browser or by a
/// cache on the way (<c>no-store</c>, so no shared cache can hand it to anyone else) and never indexed. Framing: the
/// site's pages may not be framed at all (<c>frame-ancestors 'none'</c>, set for every page in <c>ZauberSetup</c>);
/// the preview tab keeps that, and the page in its frame says <c>'self'</c> (ASP.NET Core's own default), so only a
/// page of this site, the preview tab, can show it.
/// </summary>
internal static class ContentPreviewResponse
{
    /// <summary>The <c>X-Robots-Tag</c> and the robots meta of a preview page.</summary>
    internal const string Robots = "noindex, nofollow";

    /// <summary>The headers of the preview tab: never framed.</summary>
    internal static void PrepareTab(HttpContext? httpContext) => Prepare(httpContext, framedBySite: false);

    /// <summary>The headers of the page in the tab's frame: framed by this site only.</summary>
    internal static void PrepareFrame(HttpContext? httpContext) => Prepare(httpContext, framedBySite: true);

    private static void Prepare(HttpContext? httpContext, bool framedBySite)
    {
        if (httpContext is not { Response.HasStarted: false } context)
        {
            return;
        }

        var headers = context.Response.Headers;
        headers.CacheControl = "no-store";
        headers.Pragma = "no-cache";
        headers["X-Robots-Tag"] = Robots;
        if (framedBySite)
        {
            // Replaces the frame-ancestors 'none' the interactive render mode's options put on every page; the page
            // has no other Content-Security-Policy of ZauberCMS's
            headers.ContentSecurityPolicy = "frame-ancestors 'self'";
            headers.XFrameOptions = "SAMEORIGIN";
        }
        else
        {
            headers.XFrameOptions = "DENY";
        }
    }
}
