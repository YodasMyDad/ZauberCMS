using Bunit;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Admin.ContentSection;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The Info view's version history (<see cref="ContentVersions"/>, R3.10; mock-up <c>04-workspace-info</c>): what it
/// loads when the page changes.
/// </summary>
public class ContentVersionsTests
{
    // ZA-973: a save raises OnContentSaved and then OnContentChanged (AppState.NotifyContentSaved); the history handled
    // both and ran its queries twice for every save
    [Fact]
    public async Task ZA973_a_save_loads_the_history_once()
    {
        using var context = new AdminTestContext();
        var page = Guid.NewGuid();
        var versions = new HistorySite(context, page);
        var history = context.Render<ContentVersions>(p => p.Add(v => v.ContentId, page));
        history.WaitForAssertion(() => Assert.Equal(1, versions.Queries));

        var appState = context.Services.GetRequiredService<AppState>();
        await history.InvokeAsync(() => appState.NotifyContentSaved(new Content { Id = page }, "admin"));
        history.WaitForAssertion(() => Assert.Equal(2, versions.Queries));
        Assert.Equal(2, versions.Queries);

        // Another page's save loads nothing
        await history.InvokeAsync(() => appState.NotifyContentSaved(new Content { Id = Guid.NewGuid() }, "admin"));
        Assert.Equal(2, versions.Queries);
    }

    /// <summary>What the history is given: its versions (one, the page's first), the admin's state and services.</summary>
    internal sealed class HistorySite
    {
        public HistorySite(AdminTestContext context, Guid pageId,
            Func<PublishContentVersionParameters, Task<HandlerResult<ContentVersion>>>? restore = null)
        {
            Version = new ContentVersion { ContentId = pageId, VersionNumber = 1, Status = ContentVersionStatus.Published };
            AdminRenderer.AddActionsMenuServices(context.Services);
            context.Services.AddSingleton(Fake<IContentVersioningService>.Create((method, args) => method.Name switch
            {
                nameof(IContentVersioningService.GetContentVersionsAsync) => Query(),
                nameof(IContentVersioningService.PublishVersionAsync) when restore != null =>
                    restore((PublishContentVersionParameters)args![0]!),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));
            context.Services.AddSingleton(new UserManager<User>(
                Fake<IUserStore<User>>.Create((_, _) => null), null!, null!, null!, null!, null!, null!, null!, null!));
        }

        public ContentVersion Version { get; }

        public int Queries { get; private set; }

        private Task<PaginatedList<ContentVersion>> Query()
        {
            Queries++;
            return Task.FromResult(new PaginatedList<ContentVersion> { Items = [Version], TotalItems = 1, TotalPages = 1 });
        }
    }
}
