using System.Reflection;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Admin.ContentSection;
using ZauberCMS.Components.Shared;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The content workspace (<see cref="ContentEditor"/>) when what it calls fails: a page whose load throws (ZA-971);
/// Clear changes or a version restore refused after the user agreed to discard their unsaved changes (ZA-974).
/// </summary>
public class ContentEditorFailureTests
{
    // ZA-971: the page's load threw (the database down) and the exception went to the page's error boundary ("… could not
    // be shown"); guide §7.9 wants a load's failure in place, with Retry, and the band kept
    [Fact]
    public void ZA971_a_page_whose_load_throws_shows_the_inline_error_and_Retry_loads_it()
    {
        using var site = new EditorSite(failFirstLoad: true);
        var editor = site.Render();

        var error = editor.WaitForElement(".zauber-ws .zauber-load-error");
        Assert.Equal("alert", error.GetAttribute("role"));
        Assert.Equal("Content could not be loaded", error.QuerySelector(".zauber-alert-title")!.TextContent.Trim());
        Assert.Single(editor.FindAll(".zauber-ws-head button[aria-label^='Back to']"));
        Assert.Empty(editor.FindAll(".zauber-footer-actions"));
        Assert.Empty(editor.FindAll("input.zauber-name-input"));

        // Retry loads it again: the page, its name and its footer
        editor.Find(".zauber-load-error-retry").Click();
        editor.WaitForAssertion(() => Assert.Equal("Old news", editor.Find("input.zauber-name-input").GetAttribute("value")));
        Assert.Empty(editor.FindAll(".zauber-load-error"));
        Assert.Single(editor.FindAll(".zauber-ws > .zauber-footer-actions"));
        Assert.Equal(2, site.PageLoads);
    }

    // ZA-971 (review): after a failed load, a change to the page elsewhere reads it again in the background; the page
    // still waits for Retry, with no band, cards or footer of a page that half loaded
    [Fact]
    public async Task ZA971_a_change_elsewhere_after_a_failed_load_leaves_the_error_until_Retry()
    {
        using var site = new EditorSite(failFirstLoad: true);
        var editor = site.Render();
        editor.WaitForElement(".zauber-ws .zauber-load-error");

        var appState = site.Context.Services.GetRequiredService<ZauberCMS.Core.Shared.AppState>();
        await editor.InvokeAsync(() => appState.NotifyContentChanged(site.Page, "another admin"));
        editor.WaitForAssertion(() => Assert.Equal(2, site.PageLoads));
        Assert.Single(editor.FindAll(".zauber-load-error"));
        Assert.Empty(editor.FindAll(".zauber-footer-actions"));
        Assert.Empty(editor.FindAll("input.zauber-name-input"));

        editor.Find(".zauber-load-error-retry").Click();
        editor.WaitForAssertion(() => Assert.Equal("Old news", editor.Find("input.zauber-name-input").GetAttribute("value")));
        Assert.Single(editor.FindAll(".zauber-ws > .zauber-footer-actions"));
    }

    // ZA-974: the user's unsaved edits, then Clear changes and Discard: the edits were marked as saved before the clear
    // ran, so when it was refused they stayed on screen with no "Unsaved changes" and no guard, and the next Save wrote
    // them. They are dropped only once it has worked
    [Fact]
    public async Task ZA974_a_refused_Clear_changes_keeps_the_edits_marked_unsaved()
    {
        using var site = new EditorSite(draft: true);
        var editor = site.Render();
        await EditNameAsync(editor);

        await editor.Find(".zauber-publish-toggle").ClickAsync(new MouseEventArgs());
        await editor.FindAll(".zauber-publish-menu button").Single(b => b.TextContent.Contains("Clear changes", StringComparison.Ordinal))
            .ClickAsync(new MouseEventArgs());

        editor.WaitForAssertion(() => Assert.Equal(1, site.Clears));
        Assert.Equal(1, site.Prompt.Asked);
        // Drawn again, as the next event on the page draws it: still unsaved
        editor.Render();
        Assert.Single(editor.FindAll(".zauber-unsaved-status"));
        Assert.Equal("Edited news", editor.Find("input.zauber-name-input").GetAttribute("value"));
    }

    // ZA-974: the same for a version restored from the Info view's history, refused by the service
    [Fact]
    public async Task ZA974_a_refused_version_restore_keeps_the_edits_marked_unsaved()
    {
        using var site = new EditorSite(versions: true);
        var menu = site.Context.Render<AdminContextMenu>();
        var editor = site.Render();
        await EditNameAsync(editor);

        await editor.WaitForElement("button[aria-label='Actions for version 1']").ClickAsync(new MouseEventArgs());
        await menu.FindAll(".zauber-action-menu .rz-navigation-item")
            .Single(li => li.QuerySelector(".rz-navigation-item-text")!.TextContent.Trim() == "Restore")
            .QuerySelector(".rz-navigation-item-wrapper")!.ClickAsync(new MouseEventArgs());

        editor.WaitForAssertion(() => Assert.Equal(1, site.Restores));
        Assert.Equal(1, site.Prompt.Asked);
        // Drawn again, as the next event on the page draws it: still unsaved
        editor.Render();
        Assert.Single(editor.FindAll(".zauber-unsaved-status"));
        Assert.Equal("Edited news", editor.Find("input.zauber-name-input").GetAttribute("value"));
    }

    private static async Task EditNameAsync(IRenderedComponent<ContentEditor> editor)
    {
        var name = editor.WaitForElement("input.zauber-name-input");
        await name.ChangeAsync(new ChangeEventArgs { Value = "Edited news" });
        editor.WaitForAssertion(() => Assert.Single(editor.FindAll(".zauber-unsaved-status")));
    }

    /// <summary>The editor on its page for one stored page, with what it is given in the admin.</summary>
    internal sealed class EditorSite : IDisposable
    {
        public EditorSite(bool failFirstLoad = false, bool draft = false, bool versions = false)
        {
            Type = new ContentType { Name = "Text Page", Alias = "textPage" };
            Type.Tabs.Add(new Tab { Name = "Content", SortOrder = 1 });
            Page = new Content { Name = "Old news", ContentTypeId = Type.Id, ContentType = Type, Published = true };
            Page.Path = [Page.Id];
            if (draft)
            {
                Page.UnpublishedContentId = Guid.NewGuid();
            }

            List<ContentVersion> history = versions
                ?
                [
                    new ContentVersion { ContentId = Page.Id, VersionNumber = 2, Status = ContentVersionStatus.Published },
                    new ContentVersion { ContentId = Page.Id, VersionNumber = 1, Status = ContentVersionStatus.Published }
                ]
                : [];

            AdminRenderer.AddActionsMenuServices(Context.Services);
            Context.Services.AddSingleton<IUnsavedChangesPrompt>(Prompt);
            Context.Services.AddSingleton(Fake<IContentService>.Create((method, args) => method.Name switch
            {
                nameof(IContentService.GetContentAsync) => LoadPage(failFirstLoad),
                nameof(IContentService.GetContentTypeAsync) => Task.FromResult<ContentType?>(Type),
                nameof(IContentService.ClearUnpublishedContentAsync) => RefusedClear(),
                _ => DefaultResult(method.ReturnType)
            }));
            Context.Services.AddSingleton(Fake<IMembershipService>.Create((method, _) => DefaultResult(method.ReturnType)));
            Context.Services.AddSingleton(Fake<IContentVersioningService>.Create((method, _) => method.Name switch
            {
                nameof(IContentVersioningService.GetContentVersionsAsync) => Task.FromResult(new PaginatedList<ContentVersion>
                    { Items = history, TotalItems = history.Count, TotalPages = 1 }),
                nameof(IContentVersioningService.PublishVersionAsync) => RefusedRestore(),
                _ => DefaultResult(method.ReturnType)
            }));
            Context.Services.AddSingleton(new UserManager<User>(Fake<IUserStore<User>>.Create((_, _) => null), null!, null!,
                null!, null!, null!, null!, null!, null!));
            Context.Services.AddSingleton(Fake<IBackOfficeAccessService>.Create((method, _) => method.Name switch
            {
                nameof(IBackOfficeAccessService.CanOpenSectionAsync) => Task.FromResult(true),
                _ => DefaultResult(method.ReturnType)
            }));
        }

        public AdminTestContext Context { get; } = new();
        public ContentType Type { get; }
        public Content Page { get; }
        public int PageLoads { get; private set; }
        public int Clears { get; private set; }
        public int Restores { get; private set; }

        // "Discard unsaved changes?" answered Discard
        public UnsavedChangesTests.FakePrompt Prompt { get; } = new(true, false);

        private Task<HandlerResult<UnpublishedContent>> RefusedClear()
        {
            Clears++;
            return Task.FromResult(new HandlerResult<UnpublishedContent>
            {
                Success = false,
                Messages = [new ResultMessage("The draft could not be cleared", ResultMessageType.Error)]
            });
        }

        private Task<HandlerResult<ContentVersion>> RefusedRestore()
        {
            Restores++;
            return Task.FromResult(new HandlerResult<ContentVersion>
            {
                Success = false,
                Messages = [new ResultMessage("The version could not be restored", ResultMessageType.Error)]
            });
        }

        public IRenderedComponent<ContentEditor> Render() =>
            Context.Render<ContentEditor>(p => p.Add(e => e.ContentId, Page.Id));

        private Task<Content?> LoadPage(bool failFirstLoad)
        {
            PageLoads++;
            return failFirstLoad && PageLoads == 1
                ? Task.FromException<Content?>(new InvalidOperationException("The database is down"))
                : Task.FromResult<Content?>(Page);
        }

        // A completed task of nothing (an empty page for a list), for the calls a test does not care about
        internal static object? DefaultResult(Type returnType)
        {
            if (!returnType.IsGenericType || returnType.GetGenericTypeDefinition() != typeof(Task<>))
            {
                return returnType == typeof(Task) ? Task.CompletedTask : null;
            }

            var resultType = returnType.GetGenericArguments()[0];
            var value = resultType.IsGenericType && resultType.GetGenericTypeDefinition() == typeof(PaginatedList<>)
                ? Activator.CreateInstance(resultType)
                : resultType.IsValueType ? Activator.CreateInstance(resultType) : null;
            return typeof(Task).GetMethod(nameof(Task.FromResult), BindingFlags.Public | BindingFlags.Static)!
                .MakeGenericMethod(resultType).Invoke(null, [value]);
        }

        public void Dispose() => Context.Dispose();
    }
}
