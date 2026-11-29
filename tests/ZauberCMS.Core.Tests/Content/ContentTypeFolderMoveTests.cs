using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// ZA-595: a content type folder could be moved into itself or into a folder below it; it and every type in it then
/// had no way up to the top of the Structure trees, which start at the types with no parent, and were gone from them.
/// The save refuses it, as a page's move below itself is refused.
/// </summary>
public class ContentTypeFolderMoveTests : IAsyncLifetime
{
    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync();

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<HandlerResult<ContentType>> SaveAsync(ContentType type)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IContentService>()
            .SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = type }, Ct);
    }

    private async Task<ContentType> StoredAsync(Guid id)
    {
        using var scope = _site.CreateScope();
        return (await scope.ServiceProvider.GetRequiredService<IContentService>()
            .GetContentTypeAsync(new GetContentTypeParameters { Id = id }, Ct))!;
    }

    private async Task<ContentType> CreateAsync(string name, Guid? parentId, bool folder = true)
    {
        var result = await SaveAsync(new ContentType { Name = name, Alias = name.ToLowerInvariant(), IsFolder = folder, ParentId = parentId });
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        return result.Entity!;
    }

    [Fact]
    public async Task ZA595_a_folder_is_not_moved_into_a_folder_below_it_or_into_itself()
    {
        var top = await CreateAsync("Top", null);
        var middle = await CreateAsync("Middle", top.Id);
        var bottom = await CreateAsync("Bottom", middle.Id);
        await CreateAsync("Article", bottom.Id, folder: false);

        foreach (var target in new[] { bottom.Id, middle.Id, top.Id })
        {
            var moved = await StoredAsync(top.Id);
            moved.ParentId = target;

            var result = await SaveAsync(moved);

            Assert.False(result.Success);
            Assert.Contains(result.Messages, m => m.Message.Contains("into itself", StringComparison.Ordinal));
            Assert.Null((await StoredAsync(top.Id)).ParentId);
        }
    }

    [Fact]
    public async Task A_folder_moves_into_another_branch_and_back_to_the_top()
    {
        var first = await CreateAsync("First", null);
        var second = await CreateAsync("Second", null);
        var inner = await CreateAsync("Inner", first.Id);

        var moved = await StoredAsync(first.Id);
        moved.ParentId = second.Id;
        Assert.True((await SaveAsync(moved)).Success);
        Assert.Equal(second.Id, (await StoredAsync(first.Id)).ParentId);

        // The second folder under the first's child is a loop through the first: refused too
        var looped = await StoredAsync(second.Id);
        looped.ParentId = inner.Id;
        Assert.False((await SaveAsync(looped)).Success);

        moved = await StoredAsync(first.Id);
        moved.ParentId = null;
        Assert.True((await SaveAsync(moved)).Success);
        Assert.Null((await StoredAsync(first.Id)).ParentId);
    }
}
