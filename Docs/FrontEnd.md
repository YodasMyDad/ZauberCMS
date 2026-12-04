# Front-End (consumer sites)

Static SSR Razor components rendered by the catch-all route. Reference implementation: `ZauberCMS.Web/`
(`Pages/`, `Layouts/`, `ContentBlocks/`, `ContentBlockPreviews/`, `Custom/`, `_Imports.razor`).

## Request flow

1. `ZauberCMS.Routing/CatchAll.razor` (`@page "/{**slug}"`) — its assembly is added to routing **last** so it never
   shadows real routes (`ZauberSetup.cs` assembly list + `ExtensionManager.GetFilteredAssemblies`).
2. `ZauberCMS.Components/Pages/EntryPage.razor` reuses the content resolved by `CultureMiddleware`
   (`CultureMiddleware.GetEntryModel(HttpContext)`), falling back to `ContentService.GetContentFromRequestAsync`.
   The lookup normalises the slug with `ContentUrl.Normalize` (lower case, no slashes around it; empty = the root
   page), so `/About-Us/` finds `about-us` on every database. Only pages that are published, not in the recycle
   bin and not blocks are served — also as a domain root or an internal-redirect target — and the `Children` it
   loads follow the same rule. Blocks have no URL. A page is served only when every page above it is published and
   not in the recycle bin too (ZA-960, RV-265), as Umbraco's published cache serves no document whose ancestor path
   isn't published: unpublishing a page takes the pages under it off the site with it, though each keeps its own
   published state, and publishing it again brings them back. When two pages have the URL, the first in tree order
   whose path is live is served. The check is one query over the path's ids, cached with the lookup.
   A page with an internal redirect (`InternalRedirectId`) shows the page it points at under its own address, as
   Umbraco's `umbracoInternalRedirectId` does. Code that wants the page itself, such as a layout that lists the root
   page's children when the root shows another page, sets `GetContentFromRequestParameters.IgnoreInternalRedirect`;
   the two answers are cached apart, and either way only a live page is returned (D80).
   `CultureMiddleware` looks content up only when the matched endpoint is the content catch-all (a route that is just
   `{**slug}`) or the Razor page at `/` (the home page has a page of its own, `Index.razor`; see
   `CultureMiddleware.IsContentEndpoint`). A site's own pages and endpoints, `/_blazor` and 404s are
   not looked up as the root page and run in the default request culture.
   A page's language is its domain's, its own, or its nearest ancestor's; with none of those it is
   `GlobalSettings.DefaultLanguage` (set by the installer), and only then `Zauber:AdminDefaultLanguage`.
   A request is on one domain at most (`DomainMatching`): of the domains whose host (and path, on whole segments)
   it matches, the one with the longest path, so `example.com/fr/…` is on `example.com/fr`, not `example.com`.
   A domain's scheme, trailing dot and slashes are ignored; one with a port (`example.com:8080`) matches only that
   port, one without matches any port. SEO redirects use the same rule for a redirect's domain.
   A domain's path is matched against the path below the site's path base (`HttpRequest.Path`, not `PathBase`), in
   the middlewares, in `EntryPage` and in a circuit alike (ZA-190, D64): under `/site`, `example.com/fr` covers
   `/site/fr/…`. Code that looks a page up from a component passes `NavigationManager.GetContentRequestUrl()` as
   `GetContentFromRequestParameters.Url`, which leaves the path base out.
3. Role-restricted content (`ContentRoles`) redirects to `Zauber:Identity:DefaultLoginRedirectUrl` unless the user has
   a role (admins always pass); the page's view is not rendered (ZA-110).
4. The view is looked up by `Content.ViewComponent` == **view type `FullName`** (namespace + class) among
   `IContentView` implementations, then rendered inside `<LayoutView>` using the view's `@layout`.
   Fallbacks: `Zauber:NotFoundComponent`, `Zauber:StarterComponent`, `Zauber:MissingView` (also full type names).
5. No live page has the URL: the site's content finders (`IContentFinder`, below) are asked, in order, which page
   the address shows. The first that names a live page wins; it is served like a page found by its URL.
6. No page at the address (and the site has content): `EntryPage` renders `Zauber:NotFoundComponent` in its layout
   with status 404 (D41). The status is set by ZauberCMS, so a site's own not-found view does not set it. It is set
   as the response starts (`HttpContext.SetStatusCodeWhenResponseStarts`), because .NET 10 sends a static render
   that ends at 404 **without its HTML**, leaving the body to status-code pages: a view or page that sets
   `HttpContext.Response.StatusCode = 404` itself is sent empty. A site page that shows a not-found view of its own
   calls `SetStatusCodeWhenResponseStarts(404)` instead. Only a response still at 200 is changed, so a redirect or
   the error page that comes later keeps its status. The registration page, when it is off, answers the same way.
   Inside an admin circuit there is no response; the view is shown.

## Content finders (Roadmap D55)

A content finder decides which page an address shows when no page has its URL: `/products/{sku}` showing one
product page for every SKU, an old URL scheme served without redirects, a page found by a code in the address.
It is ZauberCMS's form of Umbraco's `IContentFinder`; Umbraco's last-chance finder is `Zauber:NotFoundComponent`.

- Implement `IContentFinder` (`ZauberCMS.Core.Content.Interfaces`) in a public class in a scanned assembly. It is
  discovered (no registration) and built for each lookup with constructor injection.
- Finders run in `SortOrder` order, lowest first (the same value: by type full name), only after the URL lookup has
  found no live page, for the home page too. The first one that returns a result wins; returning null asks the
  next, and in the end the not-found page answers with 404. They run inside `IContentService.GetContentFromRequestAsync`,
  so the page request, `EntryPage`, the page's language for interactive components and a site's own calls all get
  the same answer. A lookup made from inside a finder (the finder, or code it calls, calling
  `GetContentFromRequestAsync`) does the URL lookup only and does not ask the finders again, so a finder that maps
  an old address to a new one can look the new one up without starting itself over.
- A result names the page by id (`new ContentFinderResult(page)` or `(page.Id)`). ZauberCMS loads that page again
  as the URL lookup would, and serves it only when it is published, not in the recycle bin, not a block and not under
  a page that is unpublished or in the recycle bin (its
  internal redirect is followed unless the lookup sets `IgnoreInternalRedirect`, role restrictions apply as usual);
  otherwise the next finder is asked. So a finder
  cannot show an unpublished page, and unpublishing the page takes every address it served off the site.
- `RouteValues` go to the view through `EntryModel.RouteValues`; `EntryPage` cascades the `EntryModel` to the view
  and its layout. `LanguageIsoCode` sets the language the page is shown in; it wins over the domain's and the
  page's own. Null gives the language of the domain the address is on, else the page's own or its nearest
  ancestor's, else the site default. A value that is not a culture name is ignored (logged once as a warning).
- A finder that throws, or whose constructor throws, is logged as an error and the next one is asked: one broken
  plugin does not take the site's not-found page down. Every finder is built for each lookup and disposed after
  it when it is `IDisposable` or `IAsyncDisposable`; the services it injects belong to the request's scope.
- ZauberCMS caches the page it loads for a finder (cleared by content saves, like a page found by its URL) but not
  the finder's own answer: a finder runs on every request for an address no page has, bots' 404s included. Keep
  it cheap, return null fast for addresses it does not handle, and cache an expensive search itself
  (`ICacheService`).
- `ContentFinderContext` gives the address as asked for (`Url`, with its query string; null when code looked a slug
  up), `Slug` in the stored URL form (lower case, no slashes around it, empty for the home page) and its
  `Segments`, `Path` in the case it was asked for (for a value whose case matters), and the culture `Domain` it
  matched. A finder that needs the request itself injects `IHttpContextAccessor` (there
  is no request inside a circuit).

```csharp
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;

namespace MySite.Routing;

/// <summary>/products/{sku} shows the site's product page for every SKU the catalogue has.</summary>
public class ProductContentFinder(IContentService contentService, IProductCatalogue catalogue) : IContentFinder
{
    public int SortOrder => 100;

    public async Task<ContentFinderResult?> FindAsync(ContentFinderContext context,
        CancellationToken cancellationToken = default)
    {
        // Only addresses of this shape; anything else is left to the next finder at once
        if (context.Segments is not ["products", var sku] || !await catalogue.ExistsAsync(sku, cancellationToken))
        {
            return null; // an unknown SKU is a 404, like any address no page has
        }

        var page = await contentService.GetContentAsync(
            new GetContentParameters { ContentTypeAlias = "productPage", Cached = true }, cancellationToken);
        return page == null
            ? null
            : new ContentFinderResult(page) { RouteValues = new Dictionary<string, object?> { ["sku"] = sku } };
    }
}
```

The product page's view reads the SKU from the cascaded `EntryModel`:

```razor
@implements IContentView
@layout MainLayout

<h1>@Product?.Name</h1>

@code {
    [Parameter] public Content? Content { get; set; }
    [Parameter] public Dictionary<string, string>? LanguageKeys { get; set; }
    [CascadingParameter] public EntryModel? Entry { get; set; }

    [Inject] public IProductCatalogue Catalogue { get; set; } = null!;
    private Product? Product { get; set; }

    protected override async Task OnParametersSetAsync()
    {
        if (Entry?.RouteValues.GetValueOrDefault("sku") is string sku)
        {
            Product = await Catalogue.GetAsync(sku);
        }
    }
}
```

The product page keeps its own URL too (`/product-page`, say), where the view is shown without a SKU: the view can
see that from `Entry?.ContentFinder` (null there) and answer 404 itself
(`HttpContext.SetStatusCodeWhenResponseStarts(404)`), and the page can be hidden from navigation and the sitemap.
For a custom routable Blazor page (`@page "/products/{Id:int}"`) outside CMS content slugs, calling
`NavigationManager.NotFound()` triggers ZauberCMS's `Router.NotFoundPage` (`ZauberNotFound`), which renders
`Zauber:NotFoundComponent` in its layout with HTTP 404.
`IProductCatalogue` stands for the site's own service.

`RenderSeoTags` gives a page served through a finder the address asked for as its canonical URL and `og:url`
(scheme, host and path, without the query string: `/products/abc-123`), not the page's own URL, so each SKU
address is its own page to search engines and the canonical never points at the base page that answers 404. The
path is taken as it was asked for, so where several spellings reach one page (`/products/ABC-123` and
`/products/abc-123`) each is its own canonical: send the others on to one spelling from the view, or render the
tags in the view itself.

## Errors (Roadmap D33)

Outside Development, a request that throws is shown `Zauber:ErrorPagePath` (default `/error`) with status 500,
through ASP.NET's exception handler, which `AddZauberCms` adds first in the pipeline. Make a content page at
`/error` to give the site its own error page (a published page with that URL; it renders with its view and layout),
or point the setting at a page or endpoint of the site. When there is nothing at that address, or it fails as well,
`ErrorPageMiddleware` sends a plain built-in page ("Something went wrong" and the request id, which is in the log
next to the exception). Keep the error page simple: if it fails for the same reason as the page (the database is
down), the built-in page is what visitors see. Empty `ErrorPagePath` adds no handler, for a site that calls
`UseExceptionHandler` itself. Development keeps the developer exception page.
The error page is requested as a GET whatever the failed request was (a failed form post is not posted to it), and
neither the installer nor a redirect rule can replace it. With no published page at the address, `EntryPage` throws
rather than render a 404, so the built-in page is sent; that shows in the log as a second error.

`/admin`, `/account`, `/api` and `/_blazor` are ZauberCMS's own, matched on whole path segments (`SitePaths.IsSystemPath`):
`/administration`, `/accounting` or `/api-docs` are ordinary pages of the site, with redirects and culture (ZA-095).

## Writing a view

```razor
@implements IContentView
@layout MainLayout

<SectionContent SectionId="MainLayout.Sections.PageHeadContent">
    <RenderSeoTags SeoAlias="SEO" Content="@Content" />
</SectionContent>

<h1>@Content!.GetValue<string>("Heading")</h1>
@foreach (var block in _blocks) { <RenderBlock Content="@block" TView="IContentBlockView" /> }

@code {
    [Parameter] public Content? Content { get; set; }
    [Parameter] public Dictionary<string, string>? LanguageKeys { get; set; }
    private IEnumerable<Content> _blocks = [];

    protected override async Task OnInitializedAsync()
        => _blocks = await Content!.GetBlocks("ContentBlocks", ContentService);
}
```

- **Every view must declare `@layout`** — `LayoutResolverService` throws otherwise.
- `LanguageKeys` are the page's language's dictionary items (Settings → Dictionary), key → text, matched **in any
  case** and without spaces round the key, as Umbraco's dictionary is (Roadmap D280): `LanguageKeys?.Get("header")`
  finds `Header` (the editor's spelling is kept). A key no item has gives the key itself, so a missing item shows on
  the page. The save refuses a second item with a key in any case (D203).
- Renaming a view class or its namespace orphans content using it; update the content types in admin.
- Copy `ZauberCMS.Web/Pages/HomeView.razor` (data loading, SEO head, blocks).
- Layouts don't receive `Content`; load what they need (e.g. `ZauberCMS.Web/Layouts/MainLayout.razor` loads the
  `Website` root with `GetContentAsync { ContentTypeAlias = "Website", Cached = true }`) and define `SectionOutlet`s.
- Services come from `_Imports.razor` `@inject`s. The `dotnet new zaubercms` template ships `_Imports.razor`,
  `Layouts/MainLayout.razor` (wiring `{SiteName}.Site.styles.css`, `ReconnectModal`, and `#blazor-error-ui`), and
  starter views that belong to your site and can be edited or replaced freely.

## Content helpers (`ZauberCMS.Core/Extensions/ContentExtensions.cs`)

| Helper | Use |
| --- | --- |
| `GetValue<T>(alias)` | Property value converted via `ToValue<T>` (JSON for complex types) |
| `GetBlocks(alias, contentService)` | Block-list items, one level, in order; unpublished excluded |
| `GetBlockItems(alias, contentService)` | The same blocks, each with its settings row (`BlockItem`), below "Blocks" |
| `GetMediaItems` / `GetMedia` | Media picker values |
| `GetMediaWithCropsAsync` | Media picker values with each pick's crops (`MediaWithCrops`), below "Images and crops" |
| `GetImageCropperAsync` / `GetImageCropper` | Image Cropper values (`ImageCropperValue`), below "Images and crops" |
| `GetContentItems` / `GetContent` | Content picker values: the pages a visitor is served, so one unpublished, in the recycle bin or under a page that is (ZA-960) is left out |
| `GetUsers` / `GetUser` | User picker values |
| `NavigationItems`, `Content.Url` | Menus and links (`NavigationItems(alias, contentService)` gives the navigation editor's items with each page item's `Url` the page's link now, `/blog`, at every level, a value stored before without the slash too; under a path base write `NavigationManager.ToSiteUrl(item.Url)`; ZA-941. `Content.Url` is the stored form, `blog`; `NavigationManager.ToSiteUrl(content)` gives the link, `/blog`, or `/site/blog` under a path base; `ContentUrl.SiteRelative(content)` is the site path `/blog`; the `Url()` extension is obsolete, D57) |

Use `Cached = true` on every `QueryContentAsync`/`GetContentAsync` on the request path.

A media folder's items in the order the admin shows them (a folder's Sort, then name; Roadmap D471): `QueryMediaAsync`
with `WhereClause = m => m.ParentId == folderId`, `OrderBy = GetMediaOrderBy.SortOrder` and
`Cached = true` (a page's children are in `SortOrder` too, `GetContentsOrderBy.SortOrder`).

## Images and crops (Roadmap D242, D243, D250–D256)

ZauberCMS resizes an image when it is served (ImageResize, `Zauber:ImageResize`): `media/…/photo.jpg?width=800`
fits it inside the size, never bigger than the original unless `AllowUpscale`, turned as its EXIF orientation says
(a phone photo stored on its side is resized upright, as the browser shows the original, D250). A **crop** fills the size instead,
cut from the image: `rmode=crop` with the size, and `rxy=left,top` (the focal point, fractions) or
`cc=x1,y1,x2,y2` (an area, Umbraco's coordinates: from the left, top, right and bottom edges). ZauberCMS's crop step
serves those (in front of ImageResize, after the restricted-media check, so restricted and recycled media stay
refused); every other query is ImageResize's as before. Every value is checked (a size inside ImageResize's bounds,
fractions 0–1, an area left, one value each: 400 otherwise), the image's EXIF orientation is applied first, the
copy keeps the original's kind (JPEG, PNG, WebP; any other becomes a PNG) and is kept with the image's other
resized copies, so a permanent delete removes it (D63). As many crops are made at once as the server has
processors, and one nobody waits for any more is not started. A URL with `rmode=crop`, or with `cc` or `rxy` and no
`rmode`, that only fitted before now crops (release notes).

Write the addresses with the helpers, not by hand. A view reads an Image Cropper property:

```razor
@* Leave this out where the site's _Imports.razor injects it already *@
@inject IMediaService MediaService

@if (_hero != null)
{
    <img src="@_hero.GetCropUrl("banner")" alt="@_hero.Media?.AltTag" width="1200" height="400"/>
    <img src="@_hero.GetCropUrl(640, 360)" alt=""/>   @* any size, round the focal point *@
}

@code {
    [Parameter] public Content? Content { get; set; }
    private ImageCropperValue? _hero;   // ZauberCMS.Core.Media.Models

    protected override async Task OnInitializedAsync()
        => _hero = await Content!.GetImageCropperAsync("heroImage", MediaService);
}
```

- `GetImageCropperAsync(alias, mediaService)` loads the media item (cached): `Src` is its address now and `Media` its
  name and alt text; null when there is no image or the item is gone or recycled. `GetImageCropper(alias)` reads the
  stored value without a query (null when there is no image). Both give the crops the property's settings define
  when the content's type is loaded with it (the page a request shows has it), so a crop added to the settings later
  follows the focal point until an editor chooses its area; without it, the crops stored with the value.
  `GetValue<ImageCropperValue>(alias)` is the stored JSON as it is.
- `GetCropUrl(alias)` is the crop at its width and height: the area chosen by hand, else round the focal point; null
  for an alias the value does not have. `GetCropUrl(width, height)` is any size round the focal point (a thumbnail,
  `srcset`). Both take an optional `quality`. `GetCropArea(crop, width, height)`, given the image's size as it is
  shown (turned as its EXIF orientation says), gives the area a crop shows as fractions (for an `object-position` of
  your own).
- A media item cut round its own focal point (set on its media page, D252; the centre when it has none):
  `media.GetCropUrl(400, 300)`; fitted inside a size: `media.GetResizeUrl(800)` (in place of `media.Url + "?width=800"`,
  so the address is signed when the site signs). `media.GetFocalPoint()` / `SetFocalPoint(…)` read and set it.
- **Crops on a Media Picker** (D251–D254, Umbraco's Media Picker 3): when the picker's settings define crops (or let a
  pick have its own focal point), an editor sets each picked image's focal point and crop areas by the pick.
  `GetMediaWithCropsAsync(alias, mediaService)` gives the picks in order as `MediaWithCrops`: `Media`, `Url`,
  `LocalCrops` (an `ImageCropperValue`: the pick's focal point, else the media item's; the settings' crops with the
  pick's areas) and the same `GetCropUrl(alias)` / `GetCropUrl(width, height)`:

  ```razor
  @foreach (var image in await Content!.GetMediaWithCropsAsync("gallery", MediaService))
  {
      <img src="@image.GetCropUrl("square")" alt="@image.Media.AltTag" width="300" height="300"/>
  }
  ```

  The settings are read from the page's content type when it is loaded with the page (as for the Image Cropper);
  without it, each pick's crops and focal point as stored. `GetMediaItems` reads the same property as before (the
  media items, no crops).
- The addresses are the media item's, relative to the page's base address (`media/…`), so they keep a path base
  (D101). Don't start them with `/`.
- **Media served from elsewhere** (a storage provider whose files are on a CDN or a bucket that resizes): register an
  `IImageUrlGenerator` of your own (`ZauberCMS.Core.Media.Interfaces`, Umbraco's `IImageUrlGenerator`) as a singleton
  after `AddZauberCms`, writing that service's query string from `ImageUrlOptions` (size, quality, mode, focal point,
  crop area). The helpers use the site's registered generator when they are not given one, in a request or a circuit
  (D256), as Umbraco's `GetCropUrl` does; outside them (a test, a background job) ZauberCMS's own
  (`ImageResizeUrlGenerator.Default`, which signs nothing), so pass one there: `GetCropUrl("banner", generator)`.
  Subclass `ImageResizeUrlGenerator` to add a parameter; with signing on, call its constructor that takes
  `IOptions<ZauberSettings>` (the parameterless one signs nothing, and a start-up warning says so) and sign a query of
  your own with its `Sign`.
- **Signed image addresses** (ZP-081, D255, Umbraco's `Imaging:HMACSecretKey`): set `Zauber:ImageResize:HmacSecretKey`
  to a long random string (at least 32 characters; a shorter one stops the start) and every resize or crop address
  the helpers, the admin and `IImageUrlGenerator` write carries `hmac=`, and one without it, or with one that does
  not match its path and commands (`width`, `height`, `quality`, `rmode`, `rxy`, `cc`), is refused with 400, so
  visitors cannot make the server build sizes and crops the site never wrote. The original (`media/…/photo.jpg`, no
  command) needs none. An address written by hand (`?width=800`) is refused too: write it with `GetResizeUrl` or a
  helper. The signature covers the path below the path base (written with it, it is also taken), its case and slashes
  as the server reads them, and leaves other values (`v=`) out. Changing the secret makes the addresses written before
  fail until their page is shown again (a CDN or a browser holding a page keeps the old ones). Restricted and recycled
  media are refused for their sign-in before the signature is checked. Empty (the default) signs nothing.

## Under a path base (Roadmap D101, D140–D143)

A site can run below a path base: `app.UsePathBase("/site")` before `app.AddZauberCms<App>()` (behind a proxy that
passes `/site/…` on as it is), or an IIS virtual directory. `Zauber:ForwardedHeaders` reads `X-Forwarded-For` and
`X-Forwarded-Proto` only: behind a proxy that takes the prefix off and sends `X-Forwarded-Prefix`, the site adds
ASP.NET Core's own `app.UseForwardedHeaders(...)` with `ForwardedHeaders.XForwardedPrefix` (and its proxies) before
`AddZauberCms<App>()`. Pages are matched below the path base (D64), and every address on the site keeps it:

- **Links to pages:** `href="@NavigationManager.ToSiteUrl(page)"` (`/site/blog`; null for content with no URL),
  and a site path such as the home page through `NavigationManager.ToSiteUrl("/")` (D140). `ContentUrl.SiteRelative(page)`
  is the site path without the path base (`/blog`): what rich text stores, and what server code puts
  `Request.PathBase` in front of. `href="/"` and `href="@ContentUrl.SiteRelative(page)"` leave the site; the
  template's layout and the sample site link the right way, and `Security/PathBaseNavigationTests` checks them.
- **Static files and media:** `@Assets["css/site.css"]` and a media item's `Url` (`media/…`, also a
  `GetMediaItems` fallback such as `assets/img/header.jpg`) are relative to the page's `<base href>`, which
  `App.razor` sets to the path base. Don't start them with `/`.
- **Rich text:** a link an editor made to a page with the link dialog's Content tab (it carries `data-contentid`) is
  rendered below the path base by the default sanitiser, in a page, a circuit or a block preview; the stored HTML
  keeps the site path, so the site can move to another path base (D141). An address an editor typed (`/contact`) is
  rendered as typed, as Umbraco does: link to pages with the Content tab. The sanitiser's result is for the page it
  is rendered on: sanitise the stored HTML once, when it is rendered, and don't store or sanitise the result again,
  or page links get the path base twice (ZA-292).
- **SEO redirects:** a target on this site (`/new-page`) is sent below the path base (`/site/new-page`), as the From
  URL is matched below it; a full address is sent as it is (D142).
- **SEO tags and sitemaps:** `RenderSeoTags` builds the canonical URL and `og:url` from the base address, path base
  included. A sitemap's addresses start with its Domain as typed: put the path base in it (`https://example.com/site`).
  A page restricted to members, on itself or under an ancestor, is not listed (D482). The file is written at run time
  and is not a static web asset (D480).
- **Cookies:** ASP.NET Core writes a site's sign-in, external sign-in and antiforgery cookies at its path base, and
  a browser sends the cookies of a longer path first. Under a path base the first cookie of a name is read, the
  site's own, so a cookie of the same name at `/` (a site at the host's root, or this one before it moved) no longer
  stops the sign-in or a form post (D143); at the host's root nothing changes. The rule assumes the site's cookie is
  the one at the longest path: a site under a path base that writes a cookie above it (`Cookie.Path = "/"`) reads a
  same-named one still at its path base first, until that one expires or is cleared, and of two at one path (a
  changed `Cookie.Domain`) the older is read (ZA-295). A site that wants the framework's rule back sets a cookies
  feature of its own (an `IRequestCookiesFeature` of its own type) in a middleware before `AddZauberCms<App>()`;
  ZauberCMS keeps it (ZA-294). A site that wants cookie names of its own (two sites on one host and path) sets them
  the ASP.NET Core way after `AddZauberCms`:
  `builder.Services.ConfigureApplicationCookie(o => o.Cookie.Name = "MySite.Auth")` and
  `builder.Services.AddAntiforgery(o => o.Cookie.Name = "MySite.Antiforgery")` (a new name signs everyone out once).

## Blocks

- Front-end block component: implements `IContentBlockView`, `ContentTypeAlias` = the element type alias
  (`ZauberCMS.Web/ContentBlocks/FAQBlock.razor`). Render with `<RenderBlock Content="@block" TView="IContentBlockView"/>`.
  A change of the element type's alias gives its blocks the new one (RB.8): change the view's `ContentTypeAlias` with it.
- Admin preview is a **separate** component implementing `IContentBlockPreview` (`ZauberCMS.Web/ContentBlockPreviews/`).
  It is rendered to static HTML (`HtmlRenderer`) and shown inert: no clicks, JS, `OnAfterRender` or `@rendermode`.
  To show nested blocks with their unsaved edits, call `GetBlocks(alias, ContentService, includePendingChanges: true)`.
- **Block settings** (UI redesign R4.10e): a list's block types can each have a settings element type (the property's
  settings, `Docs/BlockListEditor.md` §12). `GetBlockItems(alias, contentService)` gives each published block with its
  settings row, `BlockItem(Block, Settings)`, in one query cached under the Content prefix (Settings is null for a
  block with none; a settings row has no publish state of its own). Render each with
  `<RenderBlock Content="@item.Block" Settings="@item.Settings" TView="IContentBlockView"/>`. A view that wants them
  implements `IContentBlockSettings` with `[Parameter] public Content? Settings { get; set; }`; one that does not is
  given no `Settings` (a component is refused a parameter it does not declare), so views made before settings keep
  working. An admin preview does the same: `BlockPreview` gives a preview that implements `IContentBlockSettings` the
  settings it is handed (the Block List hands each block's settings row, the edit's newest once its block panel kept
  them, R4.10d), and
  `GetBlockItems(alias, ContentService, includePendingChanges: true)` reads a nested list's with their unsaved edits.
  `GetBlocks` still gives the blocks alone.
- **A list's value** is read with `BlockListValue` (Core, `ZauberCMS.Core.Content.Models`), never as a list of ids:
  `BlockListValue.Parse(content.GetValue<string>(alias)).ContentIds` gives the blocks' ids in order (a count, say:
  the sample site's `ContentBlockPreviews/FAQ.razor`). A list whose blocks have settings is stored as pairs, which
  `GetValue<List<Guid>>` cannot read.
- A block that needs interactivity sets its own `@rendermode`; `IContentBlockView` has no render-mode member (its
  MVC-typed `RenderMode` went with the MVC rendering path, Roadmap Phase 11e). ZauberCMS renders no MVC views and
  registers controllers with MVC's view features but no Razor view engine (`AddControllers` and
  `AddMvcCore().AddViews()`); a site that wants Razor views (`.cshtml`) calls `AddControllersWithViews()` itself.
  A site's or plugin's controller can use `[ValidateAntiForgeryToken]`, `[AutoValidateAntiforgeryToken]` and
  `[IgnoreAntiforgeryToken]` (D60): an action that checks answers 400 without a valid token.
- Rich text from content is HTML: render through `IHtmlSanitizerService` rather than a raw `MarkupString`
  (`@Sanitizer.SanitizeToMarkup(Content.GetValue<string>("Text"))`). The default sanitiser also turns the
  editor's video placeholders into players: `<figure class="zauber-embed" data-embed="youtube"><iframe …>`,
  560 × 315 by attribute. Make them responsive in the site's CSS, for example
  `.zauber-embed iframe { width: 100%; height: auto; aspect-ratio: 16 / 9; }`. A site with its own
  `IHtmlSanitizerService` must call `IRichTextEmbedService.Expand` on the sanitised HTML itself, or videos do
  not show, and under a path base put the path base in front of the site path of each page link
  (`a[data-contentid]`), as the default one does (D141).
- Details: [BlockListEditor.md](BlockListEditor.md).

## JavaScript on static SSR pages (Enhanced Navigation & `PageScript`)

Front-end pages render statically and navigate through Blazor's **enhanced navigation** (`blazor.web.js` fetches the next page and patches the DOM in place). Because the browser does not reload the document on link clicks, plain inline `<script>` tags inside views or blocks do not re-execute on navigation and client-side DOM changes can collide with Blazor's diffing.

ZauberCMS ships the official ASP.NET Core Blazor `<PageScript>` pattern out of the box: `ZauberCMS.Components.Shared.PageScript` renders `<page-script src="@Src">`, and `ZauberCMS.Components`'s JavaScript initializer (`_content/ZauberCMS.Components/ZauberCMS.Components.lib.module.js`, discovered automatically by `blazor.web.js` and kept in the front-end `<ImportMap>`) manages each ES module's lifecycle across enhanced navigations — sites do not need to copy a `*.lib.module.js` file of their own.

```razor
@* In a layout, view or block (e.g. SliderBlock.razor with collocated SliderBlock.razor.js) *@
<PageScript Src="./ContentBlocks/SliderBlock.razor.js" />
```

Collocated `.razor.js` modules export up to three lifecycle functions:

- `onLoad()` — runs once when the module is first mounted on the page. Bind global/delegated listeners here (using an `AbortController` so `onDispose()` cleans them all up at once).
- `onUpdate()` — runs after `onLoad()` and after every `enhancedload` while the `<PageScript>` remains on the page. Re-sync DOM state (for example closing a mobile drawer, re-applying a theme class on `<html>`, or initializing newly inserted widgets and tearing down detached ones).
- `onDispose()` — runs when an enhanced navigation removes the `<PageScript>` from the page. Stop timers (`clearInterval`/`clearTimeout`), destroy third-party widget instances, and abort event listeners here.

Follow these rules whenever front-end JavaScript interacts with static SSR markup under enhanced navigation:

1. **Never guard event listeners with `data-*` attributes on server-rendered elements.** Blazor's DOM patcher reuses matching elements across navigations (keeping their existing JS listeners) while stripping client-added attributes that are absent from the server HTML. Checking `el.dataset.bound === 'true'` after `enhancedload` will see the attribute stripped and attach duplicate click/touch listeners (causing toggle buttons to open and immediately close on one tap). Use `document`-level event delegation bound once in `onLoad()`, or track bound elements in a JS `WeakSet`.
2. **Isolate DOM-mutating widgets with a unique `data-permanent` attribute.** Blazor matches elements across navigations by tag name and `data-permanent` attribute value. A third-party library that rewrites inner markup or runs timers (carousels such as Slicker/Swiper, syntax highlighters, comment iframes, maps) should sit on an element with a block-unique `data-permanent` value (for example `data-permanent="@($"slider-{Content.Id:N}")"`). Navigating to another page gives that slot a different `data-permanent` value (or none), so Blazor detaches the old widget cleanly instead of morphing it into the next page's markup; track active instances in a `Map<Element, Instance>` so `onUpdate()` tears down any `!el.isConnected` instances and `onDispose()` tears down all of them.
3. **Wait for deferred third-party globals on initial load.** `blazor.web.js` can start and run `onLoad()`/`onUpdate()` before `<script defer>` CDN libraries finish executing. If a global such as `window.Slicker`, `window.GLightbox`, or `window.hljs` is not present yet during initial load, defer initialization to `DOMContentLoaded` / `load`.
4. **Blazor enhanced navigation events.** In addition to `<PageScript>`, Blazor exposes `enhancednavigationstart`, `enhancedload`, and `enhancednavigationend` via `Blazor.addEventListener(...)`. For an individual link or container that must always do a full browser load (for example `/rss.xml` or a download endpoint), add `data-enhance-nav="false"`.

## Interactivity

Opt in per component: `@rendermode InteractiveServer` on the child (e.g. `ZauberCMS.Web/Custom/ContactForm.razor`).
The component runs in the language of the page it is on (`ContentCultureCircuitHandler`), like the page itself.
With enhanced navigation, a component that is on both pages is kept, not started again, and Blazor does not
re-render it: it still shows what it rendered on the previous page until it next updates (then in the new page's
language). A per-page `@key` (for example `@key="Content?.Id"`) makes it start fresh on each page (Blazor matches
kept components by type and key).
SSR forms use `EditForm` + `FormName` + `[SupplyParameterFromForm]`. Never Radzen on the front-end.

- **Prerender state and streaming (.NET 10/11):** On prerendered interactive components, decorate loaded state
  properties with `[PersistentState]` so data loaded during SSR is reused when the circuit connects instead of being
  queried twice. On static SSR views or child components with slow external calls, `[StreamRendering]` works out of the
  box.
- **Reconnection and mobile sleep/wake (`ReconnectModal`):** `App.razor` loads `_framework/blazor.web.js` for the whole
  site. Static SSR front-end pages hold no SignalR circuit, so mobile sleep/backgrounding does not interrupt them. When
  a page renders an `@rendermode InteractiveServer` component (or in `/admin`), `blazor.web.js` manages automatic
  reconnection through `#components-reconnect-modal`: `/admin` renders ZauberCMS's token-styled, localised
  `AdminReconnectModal`, and the starter template's `MainLayout.razor` renders `Layouts/ReconnectModal.razor`, which
  retries automatically on `visibilitychange` when a sleeping browser tab returns and reloads cleanly if the server
  expired the circuit. If you write your own layout for interactive front-end pages, keep a `ReconnectModal` and
  `#blazor-error-ui` in it.
- **WebAssembly / Auto render modes and third-party Blazor plugins:** `builder.AddZauberCms(...)` returns
  `IRazorComponentsBuilder` and `app.AddZauberCms<App>()` returns `RazorComponentsEndpointConventionBuilder`, so a site
  can chain `.AddInteractiveWebAssemblyComponents()`, `.AddInteractiveWebAssemblyRenderMode()`,
  `.AddAdditionalAssemblies(...)`, or `.AddCircuitOptions(...)` directly without replacing ZauberCMS's bootstrap.
  `App.razor` also loads `{EntryAssembly}.styles.css` in `/admin` when present, so custom admin pages, dashboards, and
  third-party Blazor plugins using `.razor.css` CSS isolation load their styles automatically.

**Custom components** (`ICustomContentComponent`): components an editor puts on a page with the "Custom Component
Picker" property editor; the view renders the chosen ones with
`<RenderCustomContent Content="@Content" CustomComponents="@Content.GetValue<List<string>>("alias")" />`
(`ZauberCMS.Web/Pages/ContactView.razor`, `ZauberCMS.Web/Custom/ContactForm.razor`). A component is given
`[Parameter] public Guid ContentId`, the id of the page it is on, not the page: the parameters of a component with
`@rendermode` are serialised into the HTML, and the whole page graph does not belong there (ZA-126, D58). One that
needs the page loads it: `await ContentService.GetContentAsync(new GetContentParameters { Id = ContentId, Cached = true })`
(only a published page that is not in the recycle bin is returned by default).

## Preview of a saved draft (UI redesign R3.12)

An editor sees a page's saved draft, before it is published, at `/admin/content/preview/{id}` (the admin's Save and
preview opens it; `ContentPreview.Url(id)`, through `NavigationManager.ToSiteUrl` under a path base). That tab is
ZauberCMS's: its bar ("Preview mode", Exit preview) under a frame, and the frame (`…/{id}/page`) renders the page with
`EntryPage`, the path a live page takes: the page's own view and layout, static, its language and dictionary, its
public access. Views need no change:

- `Content` is the draft: the stored draft's name, URL, view and values over the live page (a page never published as
  saved). `Content.IsPreview` is true on it and on its blocks; a view or layout may read it, for example to leave out
  the site's analytics (a layout reads it from the cascaded `EntryModel.Content`).
- `GetBlocks(alias, contentService)` and `GetBlockItems(alias, contentService)` give each block (and its settings row)
  as its saved draft and leave out a block switched off, at every level. Everything else the page reads is live: other pages, children lists, links, navigation, pickers, media. A
  link in the frame goes to the live site. A page under an unpublished page is previewed as any other: the live
  path rule (ZA-960) is the live site's, and so is the page's member check (Public access): the preview's route lets
  in only the users who may open Content, who preview every page whatever its roles (ZA-963).
- No domain applies (the preview is on the admin's address): the page's language is its own, else the nearest set
  above it, else the site's default. An internal redirect is followed, to that page's saved draft.
- The frame's page is a sandboxed same-site frame (Umbraco's: scripts, forms; no pop-ups or top-level navigation),
  `noindex` and never cached. Every site page is sent with `Content-Security-Policy: frame-ancestors 'none'`; the
  frame's page alone says `'self'`. A site that adds its own `frame-ancestors 'none'` or `X-Frame-Options: DENY` to every
  response must leave `/admin/content/preview` out, or the preview shows an empty frame.
- An interactive component (`@rendermode`) in the frame runs in the page's language, as on the site
  (`ContentCultureCircuitHandler`), though its circuit is under `/admin`.

## Discovery of site code

The host's entry assembly is scanned automatically. Views/blocks/plugins in other class libraries must be passed to
`builder.AddZauberCms(typeof(SomeType).Assembly)`.
