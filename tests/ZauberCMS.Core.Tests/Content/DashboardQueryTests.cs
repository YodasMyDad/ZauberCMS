using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// R8.2 &amp; R8.3 Core query tests: <see cref="DataGridContentParameters.IncludeParent"/> and
/// <see cref="DataGridContentParameters.OnlyUnpublished"/> load parent/unpublished rows without loading
/// <see cref="Models.Content.PropertyData"/>; <see cref="QueryContentTypesParameters.IncludeLastUpdatedBy"/> and
/// <see cref="GetContentTypesOrderBy.NameDescending"/> power the Structure dashboard.
/// </summary>
public class DashboardQueryTests : IAsyncLifetime
{
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private TestSite _site = null!;

    public async ValueTask InitializeAsync() =>
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetDataGridContent_IncludeParent_and_OnlyUnpublished_omit_PropertyData()
    {
        var type = await _site.CreateContentTypeAsync("article");
        var parent = await _site.CreateContentAsync(type, "News");
        var publishedChild = await _site.CreateContentAsync(type, "Live story", parentId: parent.Id);

        using var scope = _site.CreateScope();
        var contentService = scope.ServiceProvider.GetRequiredService<IContentService>();
        var draftSave = await contentService.SaveContentAsync(new SaveContentParameters
        {
            Content = new Core.Content.Models.Content
            {
                Name = "Draft story",
                ContentTypeId = type.Id,
                ParentId = parent.Id,
                Published = false
            }
        }, Ct);
        Assert.True(draftSave.Success);
        var draftChild = draftSave.Entity!;

        var result = await contentService.GetDataGridContentAsync(new DataGridContentParameters
        {
            IncludeParent = true,
            OnlyUnpublished = true,
            Take = 50
        }, Ct);

        var row = Assert.Single(result.Items, x => x.Id == draftChild.Id);
        Assert.DoesNotContain(result.Items, x => x.Id == publishedChild.Id);
        Assert.NotNull(row.Parent);
        Assert.Equal("News", row.Parent.Name);
        Assert.Empty(row.PropertyData);
    }

    [Fact]
    public async Task QueryContentTypes_IncludeLastUpdatedBy_and_NameDescending_work()
    {
        var alpha = await _site.CreateContentTypeAsync("AlphaType");
        var zeta = await _site.CreateContentTypeAsync("ZetaType");

        using var scope = _site.CreateScope();
        var contentService = scope.ServiceProvider.GetRequiredService<IContentService>();

        var result = await contentService.QueryContentTypesAsync(new QueryContentTypesParameters
        {
            IncludeElementTypes = true,
            IncludeCompositions = true,
            IncludeLastUpdatedBy = true,
            OrderBy = GetContentTypesOrderBy.NameDescending,
            AmountPerPage = 50
        }, Ct);

        var names = result.Items.Where(x => x.Id == alpha.Id || x.Id == zeta.Id).Select(x => x.Name).ToList();
        Assert.Equal(["ZetaType", "AlphaType"], names);
    }
}

public class DashboardQueryTestsOnPostgreSql : DashboardQueryTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

public class DashboardQueryTestsOnSqlServer : DashboardQueryTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
