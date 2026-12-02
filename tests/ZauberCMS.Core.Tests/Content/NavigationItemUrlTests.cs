using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// ZA-941 (UI redesign RV-255): a navigation item linked to a page is that page's link (<c>/about-us</c>), not its
/// stored URL (<c>about-us</c>), which a site writing <c>item.Url</c> into an <c>href</c> read as relative to the page
/// it was on. Values stored before (without the slash) and since (with it) both give the link; a typed address is kept.
/// </summary>
public class NavigationItemUrlTests : IAsyncLifetime
{
    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync();

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    // Linked to a page: the page's link now, whatever was stored (before v5 the stored form, since the link)
    [InlineData("about-us", "about-us", "/about-us")]
    [InlineData("/about-us", "about-us", "/about-us")]
    [InlineData("old-name", "blog/about-us", "/blog/about-us")]
    // The page not found: the stored URL as a link on this site, with or without its slash
    [InlineData("blog/gone", null, "/blog/gone")]
    [InlineData("/blog/gone", null, "/blog/gone")]
    public void ZA941_an_item_linked_to_a_page_is_the_page_s_link(string stored, string? pageUrl, string expected)
    {
        var item = new NavigationItem { Name = "About us", Url = stored, ContentId = Guid.NewGuid() };
        var page = pageUrl == null ? null : new ContentItem { Id = item.ContentId!.Value, Name = "About us", Url = pageUrl };

        Assert.Equal(expected, ContentUrl.NavigationItemUrl(item, page));
    }

    [Theory]
    [InlineData("https://www.instagram.com/fenwickhale")]
    [InlineData("mailto:hello@example.com")]
    [InlineData("#top")]
    [InlineData("team")]
    [InlineData("/team")]
    public void ZA941_a_typed_address_is_kept_as_it_was_typed(string typed) =>
        Assert.Equal(typed, ContentUrl.NavigationItemUrl(new NavigationItem { Name = "Link", Url = typed }, null));

    // A view reads the items through NavigationItems(): each item linked to a page, at every level, is the page's link,
    // an item stored before v5 ("about-us") and one stored since ("/about-us") alike; a typed one is as typed
    [Fact]
    public async Task ZA941_NavigationItems_gives_each_page_s_link_for_old_and_new_stored_values()
    {
        var type = await SaveTypeAsync();
        var about = await SavePageAsync(type, "About us", null);
        var team = await SavePageAsync(type, "Team", about.Id);
        Assert.Equal("about-us", about.Url);
        Assert.Equal("team", team.Url);

        var holder = new ContentItem { Name = "Holder", ContentTypeId = type.Id, ContentTypeAlias = type.Alias };
        holder.PropertyData.Add(new ContentPropertyValue
        {
            ContentId = holder.Id, Alias = "mainNavigation", ContentTypePropertyId = type.ContentProperties[0].Id,
            Value = JsonSerializer.Serialize(new List<NavigationItem>
            {
                // Stored before v5: the page's stored URL, no slash
                new()
                {
                    Name = "About us", Url = "about-us", ContentId = about.Id,
                    // Stored since: the link; and under it a page whose stored URL is the old form
                    Children = [new() { Name = "Team", Url = "team", ContentId = team.Id }]
                },
                new() { Name = "About us again", Url = "/about-us", ContentId = about.Id },
                new() { Name = "Gone", Url = "blog/gone", ContentId = Guid.NewGuid() },
                new() { Name = "Instagram", Url = "https://www.instagram.com/fenwickhale" }
            })
        });

        using var scope = _site.CreateScope();
        var items = await holder.NavigationItems("mainNavigation", scope.ServiceProvider.GetRequiredService<IContentService>());

        Assert.Equal(["/about-us", "/about-us", "/blog/gone", "https://www.instagram.com/fenwickhale"],
            items.Select(i => i.Url));
        Assert.Equal("/team", Assert.Single(items[0].Children).Url);
    }

    private async Task<ContentType> SaveTypeAsync()
    {
        using var scope = _site.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<IContentService>().SaveContentTypeAsync(
            new SaveContentTypeParameters
            {
                ContentType = new ContentType
                {
                    Name = "Page", Alias = "page", AllowAtRoot = true,
                    ContentProperties =
                    [
                        new PropertyType
                        {
                            Alias = "mainNavigation", Name = "Main navigation",
                            Component = "ZauberCMS.Components.Editors.NavigationProperty"
                        }
                    ]
                }
            }, Ct);
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        return result.Entity!;
    }

    private async Task<ContentItem> SavePageAsync(ContentType type, string name, Guid? parentId)
    {
        using var scope = _site.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<IContentService>().SaveContentAsync(
            new SaveContentParameters
            {
                Content = new ContentItem
                {
                    Name = name, ContentTypeId = type.Id, ContentTypeAlias = type.Alias, ParentId = parentId,
                    IsRootContent = parentId == null, Published = true
                }
            }, Ct);
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        return result.Entity!;
    }
}
