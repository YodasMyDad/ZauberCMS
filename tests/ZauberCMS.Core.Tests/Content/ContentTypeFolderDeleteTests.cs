using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// ZA-622: a content type folder holding only element types, compositions or folders was deleted (the check for what
/// is in it asked the type query, whose defaults leave those out), and what it held, still stored with the folder as
/// its parent, was gone from every Structure tree (seen in Phase 10ui-2i's browser walk: the sample site's "Shared"
/// folder and its "FAQ Item" element type). A folder with anything in it is refused now.
/// </summary>
public class ContentTypeFolderDeleteTests : IAsyncLifetime
{
    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync();

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("element type")]
    [InlineData("composition")]
    [InlineData("folder")]
    [InlineData("content type")]
    public async Task ZA622_a_folder_with_a_type_or_folder_in_it_is_not_deleted(string kind)
    {
        var folder = await CreateAsync(new ContentType { Name = "Shared", Alias = "shared", IsFolder = true });
        var inside = await CreateAsync(new ContentType
        {
            Name = "Inside", Alias = "inside", ParentId = folder.Id, IsElementType = kind == "element type",
            IsComposition = kind == "composition", IsFolder = kind == "folder"
        });

        var result = await DeleteAsync(folder.Id);

        Assert.False(result.Success);
        Assert.Contains(result.Messages, m => m.MessageType == ResultMessageType.Warning);
        Assert.True(await _site.QueryDatabaseAsync(db => db.ContentTypes.AnyAsync(x => x.Id == folder.Id, Ct)));
        Assert.Equal(folder.Id, await _site.QueryDatabaseAsync(db => db.ContentTypes.Where(x => x.Id == inside.Id)
            .Select(x => x.ParentId).SingleAsync(Ct)));
    }

    [Fact]
    public async Task ZA622_an_empty_folder_is_deleted()
    {
        var folder = await CreateAsync(new ContentType { Name = "Empty", Alias = "empty", IsFolder = true });

        var result = await DeleteAsync(folder.Id);

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        Assert.False(await _site.QueryDatabaseAsync(db => db.ContentTypes.AnyAsync(x => x.Id == folder.Id, Ct)));
    }

    private async Task<ContentType> CreateAsync(ContentType type)
    {
        using var scope = _site.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<IContentService>()
            .SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = type }, Ct);
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        return result.Entity!;
    }

    private async Task<HandlerResult<ContentType>> DeleteAsync(Guid id)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IContentService>()
            .DeleteContentTypeAsync(new DeleteContentTypeParameters { ContentTypeId = id }, Ct);
    }
}
