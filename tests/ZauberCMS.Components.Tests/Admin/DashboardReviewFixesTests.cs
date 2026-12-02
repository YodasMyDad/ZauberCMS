using System.Globalization;
using Blazored.Modal.Services;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Admin.ContentSection.Dialogs;
using ZauberCMS.Components.Admin.Dashboards;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Data.Parameters;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// Regression tests for P8 review findings on dashboards and C13 (ZA-1467, ZA-1468, ZA-1471, ZA-1473, ZA-1477).
/// </summary>
public class DashboardReviewFixesTests
{
    private static readonly User TestUser = new() { Id = Guid.NewGuid(), UserName = "ada", Name = "Ada Admin" };

    [Fact]
    public async Task ZA1467_UnpublishedContentList_retry_sets_aria_busy_and_does_not_flash_empty_state()
    {
        using var context = new AdminTestContext();
        var call = 0;
        var retryTcs = new TaskCompletionSource<DataGridResult<Content>>();
        context.Services.AddSingleton(Fake<IContentService>.Create((method, _) => method.Name switch
        {
            nameof(IContentService.GetDataGridContentAsync) => ++call == 1
                ? Task.FromException<DataGridResult<Content>>(new InvalidOperationException("DB offline"))
                : retryTcs.Task,
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var cut = context.Render<UnpublishedContentList>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[role='alert']")));

        // Click Retry while the second call stays pending
        var retryTask = cut.Find("[role='alert'] button").ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("true", cut.Find(".zauber-load-region").GetAttribute("aria-busy"));
            Assert.Empty(cut.FindAll(".zauber-empty"));
        });

        retryTcs.SetResult(new DataGridResult<Content>
        {
            Count = 1,
            Items = [new Content { Id = Guid.NewGuid(), Name = "Draft A", Published = false }]
        });
        await retryTask;
        cut.WaitForAssertion(() => Assert.Contains("Draft A", cut.Markup, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ZA1467_MainMediaDashboard_retry_sets_aria_busy_and_does_not_flash_empty_state()
    {
        using var context = new AdminTestContext();
        var call = 0;
        var retryTcs = new TaskCompletionSource<DataGridResult<Media>>();
        context.Services.AddSingleton(Fake<IImageUrlGenerator>.Create((_, _) => "/media/thumb.jpg"));
        context.Services.AddSingleton(Fake<IDataService>.Create((method, _) => method.Name switch
        {
            nameof(IDataService.GetDataGridAsync) => ++call == 1
                ? Task.FromException<DataGridResult<Media>>(new InvalidOperationException("Media offline"))
                : retryTcs.Task,
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var cut = context.Render<MainMediaDashboard>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[role='alert']")));

        var retryTask = cut.Find("[role='alert'] button").ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("true", cut.Find(".zauber-load-region").GetAttribute("aria-busy"));
            Assert.Empty(cut.FindAll(".zauber-empty"));
        });

        retryTcs.SetResult(new DataGridResult<Media>
        {
            Count = 1,
            Items = [new Media { Id = Guid.NewGuid(), Name = "Hero.jpg", MediaType = MediaType.Image, Url = "/media/hero.jpg" }]
        });
        await retryTask;
        cut.WaitForAssertion(() => Assert.Contains("Hero.jpg", cut.Markup, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ZA1467_MainContentDashboard_retry_sets_aria_busy_and_does_not_flash_empty_state()
    {
        using var context = new AdminTestContext();
        var yourCall = 0;
        var retryTcs = new TaskCompletionSource<DataGridResult<Content>>();
        context.Services.AddSingleton(Fake<IModalService>.Create((method, _) =>
            throw new InvalidOperationException($"{method.Name} was not expected")));
        context.Services.AddSingleton(Fake<IMembershipService>.Create((method, _) => method.Name switch
        {
            nameof(IMembershipService.GetCurrentUserAsync) => Task.FromResult<User?>(TestUser),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        context.Services.AddSingleton(Fake<IContentService>.Create((method, args) => method.Name switch
        {
            nameof(IContentService.GetDataGridContentAsync) when args?[0] is DataGridContentParameters p && p.LastEditedBy == TestUser.Id =>
                ++yourCall == 1
                    ? Task.FromException<DataGridResult<Content>>(new InvalidOperationException("Your activity failed"))
                    : retryTcs.Task,
            nameof(IContentService.GetDataGridContentAsync) when args?[0] is DataGridContentParameters { OnlyUnpublished: true } =>
                Task.FromResult(new DataGridResult<Content> { Count = 0, Items = [] }),
            nameof(IContentService.GetDataGridContentAsync) =>
                Task.FromResult(new DataGridResult<Content>
                {
                    Count = 1,
                    Items = [new Content { Id = Guid.NewGuid(), Name = "Home", Published = true }]
                }),
            nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(new PaginatedList<ContentType>()),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var cut = context.Render<MainContentDashboard>();
        var yourCard = cut.Find("[data-zauber-your-activity]");
        cut.WaitForAssertion(() => Assert.NotEmpty(yourCard.QuerySelectorAll("[role='alert']")));

        var retryTask = cut.Find("[data-zauber-your-activity] [role='alert'] button").ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() =>
        {
            var region = cut.Find("[data-zauber-your-activity] .zauber-load-region");
            Assert.Equal("true", region.GetAttribute("aria-busy"));
            Assert.Empty(cut.FindAll("[data-zauber-your-activity] .zauber-empty"));
        });

        retryTcs.SetResult(new DataGridResult<Content>
        {
            Count = 1,
            Items = [new Content { Id = Guid.NewGuid(), Name = "Retried Page", Published = true }]
        });
        await retryTask;
        cut.WaitForAssertion(() => Assert.Contains("Retried Page", cut.Find("[data-zauber-your-activity]").TextContent, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ZA1468_UnpublishedContentList_double_tap_show_more_issues_one_request_and_no_duplicate_keys()
    {
        using var context = new AdminTestContext();
        var firstPage = Enumerable.Range(1, 50)
            .Select(i => new Content { Id = Guid.NewGuid(), Name = $"Draft {i:00}", Published = false })
            .ToList();
        var secondPage = Enumerable.Range(51, 10)
            .Select(i => new Content { Id = Guid.NewGuid(), Name = $"Draft {i:00}", Published = false })
            .ToList();

        var moreCalls = 0;
        var moreTcs = new TaskCompletionSource<DataGridResult<Content>>();
        context.Services.AddSingleton(Fake<IContentService>.Create((method, args) => method.Name switch
        {
            nameof(IContentService.GetDataGridContentAsync) when args?[0] is DataGridContentParameters { Skip: 0 } =>
                Task.FromResult(new DataGridResult<Content> { Count = 60, Items = firstPage }),
            nameof(IContentService.GetDataGridContentAsync) =>
                Interlocked.Increment(ref moreCalls) == 1
                    ? moreTcs.Task
                    : Task.FromResult(new DataGridResult<Content> { Count = 60, Items = secondPage }),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var cut = context.Render<UnpublishedContentList>();
        cut.WaitForAssertion(() => Assert.Equal(50, cut.FindAll(".zauber-list-stack li").Count));

        var showMoreBtn = cut.Find(".zauber-list-more button");
        var tap1 = showMoreBtn.ClickAsync(new MouseEventArgs());
        // Button must be disabled while ShowMoreAsync is in flight
        cut.WaitForAssertion(() => Assert.True(cut.Find(".zauber-list-more button").HasAttribute("disabled")));
        var tap2 = cut.Find(".zauber-list-more button").ClickAsync(new MouseEventArgs());
        await Task.Yield();

        Assert.Equal(1, moreCalls);
        moreTcs.SetResult(new DataGridResult<Content> { Count = 60, Items = secondPage });
        await Task.WhenAll(tap1, tap2);

        cut.WaitForAssertion(() => Assert.Equal(60, cut.FindAll(".zauber-list-stack li").Count));
        Assert.Equal(1, moreCalls);
    }

    [Fact]
    public async Task ZA1468_MainStructureDashboard_double_tap_show_more_issues_one_request_and_no_duplicate_keys()
    {
        using var context = new AdminTestContext();
        var firstPage = Enumerable.Range(1, 20)
            .Select(i => new ContentType { Id = Guid.NewGuid(), Name = $"Type {i:00}" })
            .ToList();
        var secondPage = Enumerable.Range(21, 5)
            .Select(i => new ContentType { Id = Guid.NewGuid(), Name = $"Type {i:00}" })
            .ToList();

        var moreCalls = 0;
        var moreTcs = new TaskCompletionSource<PaginatedList<ContentType>>();
        context.Services.AddSingleton(Fake<IContentService>.Create((method, args) => method.Name switch
        {
            nameof(IContentService.QueryContentTypesAsync) when args?[0] is QueryContentTypesParameters { PageIndex: 1 } =>
                Task.FromResult(new PaginatedList<ContentType> { TotalItems = 25, Items = firstPage }),
            nameof(IContentService.QueryContentTypesAsync) =>
                Interlocked.Increment(ref moreCalls) == 1
                    ? moreTcs.Task
                    : Task.FromResult(new PaginatedList<ContentType> { TotalItems = 25, Items = secondPage }),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var cut = context.Render<MainStructureDashboard>();
        cut.WaitForAssertion(() => Assert.Equal(20, cut.FindAll(".zauber-list-stack li").Count));

        var showMoreBtn = cut.Find(".zauber-list-more button");
        var tap1 = showMoreBtn.ClickAsync(new MouseEventArgs());
        cut.WaitForAssertion(() => Assert.True(cut.Find(".zauber-list-more button").HasAttribute("disabled")));
        var tap2 = cut.Find(".zauber-list-more button").ClickAsync(new MouseEventArgs());
        await Task.Yield();

        Assert.Equal(1, moreCalls);
        moreTcs.SetResult(new PaginatedList<ContentType> { TotalItems = 25, Items = secondPage });
        await Task.WhenAll(tap1, tap2);

        cut.WaitForAssertion(() => Assert.Equal(25, cut.FindAll(".zauber-list-stack li").Count));
        Assert.Equal(1, moreCalls);
    }

    [Fact]
    public void ZA1471_MainMediaDashboard_windows_pager_to_at_most_seven_buttons()
    {
        using var context = new AdminTestContext();
        var pageItems = Enumerable.Range(1, 20)
            .Select(i => new Media { Id = Guid.NewGuid(), Name = $"Img {i:00}.jpg", MediaType = MediaType.Image, Url = $"/media/{i}.jpg" })
            .ToList();
        context.Services.AddSingleton(Fake<IImageUrlGenerator>.Create((_, _) => "/media/thumb.jpg"));
        context.Services.AddSingleton(Fake<IDataService>.Create((method, _) => method.Name switch
        {
            nameof(IDataService.GetDataGridAsync) =>
                Task.FromResult(new DataGridResult<Media> { Count = 1000, Items = pageItems }),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var cut = context.Render<MainMediaDashboard>();
        var pageButtons = cut.FindAll(".zauber-list-page");
        Assert.True(pageButtons.Count <= 7, $"Expected at most 7 page buttons, rendered {pageButtons.Count}");
        Assert.Single(pageButtons, b => b.GetAttribute("aria-current") == "page");
    }

    [Fact]
    public void ZA1471_UnpublishedContentList_windows_pager_to_at_most_seven_buttons()
    {
        using var context = new AdminTestContext();
        var pageItems = Enumerable.Range(1, 50)
            .Select(i => new Content { Id = Guid.NewGuid(), Name = $"Draft {i:00}", Published = false })
            .ToList();
        context.Services.AddSingleton(Fake<IContentService>.Create((method, _) => method.Name switch
        {
            nameof(IContentService.GetDataGridContentAsync) =>
                Task.FromResult(new DataGridResult<Content> { Count = 1000, Items = pageItems }),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var cut = context.Render<UnpublishedContentList>();
        var pageButtons = cut.FindAll(".zauber-list-page");
        Assert.True(pageButtons.Count <= 7, $"Expected at most 7 page buttons, rendered {pageButtons.Count}");
        Assert.Single(pageButtons, b => b.GetAttribute("aria-current") == "page");
    }

    [Fact]
    public async Task ZA1473_MainContentDashboard_ShowMoreYour_discards_stale_results_when_ReloadYour_overlaps()
    {
        using var context = new AdminTestContext();
        var appState = new AppState();
        context.Services.AddSingleton(appState);
        context.Services.AddSingleton(Fake<IModalService>.Create((method, _) =>
            throw new InvalidOperationException($"{method.Name} was not expected")));
        context.Services.AddSingleton(Fake<IMembershipService>.Create((method, _) => method.Name switch
        {
            nameof(IMembershipService.GetCurrentUserAsync) => Task.FromResult<User?>(TestUser),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var initialItems = Enumerable.Range(1, 5)
            .Select(i => new Content { Id = Guid.NewGuid(), Name = $"Page {i}", Published = true })
            .ToList();
        var staleMoreItem = new Content { Id = initialItems[0].Id, Name = "Stale duplicate", Published = true };
        var freshReloadItem = new Content { Id = Guid.NewGuid(), Name = "Fresh reloaded page", Published = true };

        var moreTcs = new TaskCompletionSource<DataGridResult<Content>>();
        var yourReloadCount = 0;

        context.Services.AddSingleton(Fake<IContentService>.Create((method, args) => method.Name switch
        {
            nameof(IContentService.GetDataGridContentAsync) when args?[0] is DataGridContentParameters { OnlyUnpublished: true } =>
                Task.FromResult(new DataGridResult<Content> { Count = 0, Items = [] }),
            nameof(IContentService.GetDataGridContentAsync) when args?[0] is DataGridContentParameters p && p.LastEditedBy == TestUser.Id && p.Skip > 0 =>
                moreTcs.Task,
            nameof(IContentService.GetDataGridContentAsync) when args?[0] is DataGridContentParameters p && p.LastEditedBy == TestUser.Id =>
                ++yourReloadCount == 1
                    ? Task.FromResult(new DataGridResult<Content> { Count = 10, Items = initialItems })
                    : Task.FromResult(new DataGridResult<Content> { Count = 1, Items = [freshReloadItem] }),
            nameof(IContentService.GetDataGridContentAsync) =>
                Task.FromResult(new DataGridResult<Content> { Count = 1, Items = [freshReloadItem] }),
            nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(new PaginatedList<ContentType>()),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var cut = context.Render<MainContentDashboard>();
        cut.WaitForAssertion(() => Assert.Equal(5, cut.FindAll("[data-zauber-your-activity] .zauber-dash-list > li").Count));

        // Start ShowMoreYourAsync (in-flight)
        var showMoreTask = cut.Find("[data-zauber-your-activity] .zauber-dash-more button").ClickAsync(new MouseEventArgs());

        // Trigger overlapping ReloadYourAsync via AppState while ShowMoreYourAsync is still pending
        await appState.NotifyContentChanged(freshReloadItem, "ada");
        cut.WaitForAssertion(() => Assert.Contains("Fresh reloaded page", cut.Find("[data-zauber-your-activity]").TextContent, StringComparison.Ordinal));

        // Now complete the stale ShowMoreYourAsync — it must be discarded (no stale item appended!)
        moreTcs.SetResult(new DataGridResult<Content> { Count = 10, Items = [staleMoreItem] });
        await showMoreTask;

        var rows = cut.FindAll("[data-zauber-your-activity] .zauber-dash-list > li");
        Assert.Single(rows);
        Assert.Contains("Fresh reloaded page", rows[0].TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("Stale duplicate", cut.Find("[data-zauber-your-activity]").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ZA1473_MainStructureDashboard_AppState_reload_preserves_show_more_pages()
    {
        using var context = new AdminTestContext();
        var appState = new AppState();
        context.Services.AddSingleton(appState);

        var allTypes = Enumerable.Range(1, 45)
            .Select(i => new ContentType { Id = Guid.NewGuid(), Name = $"Type {i:00}", DateUpdated = DateTime.UtcNow.AddMinutes(-i) })
            .ToList();

        context.Services.AddSingleton(Fake<IContentService>.Create((method, args) => method.Name switch
        {
            nameof(IContentService.QueryContentTypesAsync) when args?[0] is QueryContentTypesParameters p =>
                Task.FromResult(new PaginatedList<ContentType>
                {
                    TotalItems = allTypes.Count,
                    Items = allTypes.Skip((p.PageIndex - 1) * p.AmountPerPage).Take(p.AmountPerPage).ToList()
                }),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var cut = context.Render<MainStructureDashboard>();
        cut.WaitForAssertion(() => Assert.Equal(20, cut.FindAll(".zauber-list-stack li").Count));

        // Tap Show more on mobile -> 40 items shown
        await cut.Find(".zauber-list-more button").ClickAsync(new MouseEventArgs());
        cut.WaitForAssertion(() => Assert.Equal(40, cut.FindAll(".zauber-list-stack li").Count));

        // AppState notifies a change -> reload must keep all 40 shown rows, NOT collapse back to 20!
        await appState.NotifyContentTypeChanged(allTypes[0], "ada");
        cut.WaitForAssertion(() => Assert.Equal(40, cut.FindAll(".zauber-list-stack li").Count));
    }

    [Fact]
    public async Task ZA1473_MainContentDashboard_does_not_query_after_Dispose_on_AppState_event()
    {
        using var context = new AdminTestContext();
        var appState = new AppState();
        context.Services.AddSingleton(appState);
        context.Services.AddSingleton(Fake<IModalService>.Create((method, _) =>
            throw new InvalidOperationException($"{method.Name} was not expected")));
        context.Services.AddSingleton(Fake<IMembershipService>.Create((method, _) => method.Name switch
        {
            nameof(IMembershipService.GetCurrentUserAsync) => Task.FromResult<User?>(TestUser),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var unpublishedCalls = 0;
        var reloadQueriesAfterUnpublished = 0;
        var secondUnpublishedTcs = new TaskCompletionSource<DataGridResult<Content>>();
        context.Services.AddSingleton(Fake<IContentService>.Create((method, args) => method.Name switch
        {
            nameof(IContentService.GetDataGridContentAsync) when args?[0] is DataGridContentParameters { OnlyUnpublished: true } =>
                ++unpublishedCalls == 1
                    ? Task.FromResult(new DataGridResult<Content> { Count = 0, Items = [] })
                    : secondUnpublishedTcs.Task,
            nameof(IContentService.GetDataGridContentAsync) =>
                CountAndReturn(unpublishedCalls > 1),
            nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(new PaginatedList<ContentType>()),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var cut = context.Render<MainContentDashboard>();
        cut.WaitForAssertion(() => Assert.Contains("Page", cut.Markup, StringComparison.Ordinal));

        // Trigger AppState reload; it suspends on LoadUnpublishedCountAsync
        await appState.NotifyContentChanged(null, "ada");
        cut.WaitForAssertion(() => Assert.Equal(2, unpublishedCalls));

        // Dispose while the AppState reload is in flight, then complete the suspended call
        cut.Instance.Dispose();
        secondUnpublishedTcs.SetResult(new DataGridResult<Content> { Count = 0, Items = [] });
        await Task.Delay(50, Xunit.TestContext.Current.CancellationToken);

        // Must NOT continue issuing ReloadYourAsync / ReloadRecentAsync queries after disposal
        Assert.Equal(0, reloadQueriesAfterUnpublished);
        return;

        Task<DataGridResult<Content>> CountAndReturn(bool isSecondLoad)
        {
            if (isSecondLoad)
            {
                Interlocked.Increment(ref reloadQueriesAfterUnpublished);
            }

            return Task.FromResult(new DataGridResult<Content>
            {
                Count = 1,
                Items = [new Content { Id = Guid.NewGuid(), Name = "Page", Published = true }]
            });
        }
    }

    [Fact]
    public void ZA1466_MainMediaDashboard_uses_media_dash_table_class_with_narrow_type_column()
    {
        using var context = new AdminTestContext();
        context.Services.AddSingleton(Fake<IImageUrlGenerator>.Create((_, _) => "/media/thumb.jpg"));
        context.Services.AddSingleton(Fake<IDataService>.Create((method, _) => method.Name switch
        {
            nameof(IDataService.GetDataGridAsync) => Task.FromResult(new DataGridResult<Media>
            {
                Count = 1,
                Items = [new Media { Id = Guid.NewGuid(), Name = "Photo.jpg", MediaType = MediaType.Image, Url = "/media/p.jpg" }]
            }),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var cut = context.Render<MainMediaDashboard>();
        var table = cut.Find("table.zauber-list-table");
        Assert.Contains("zauber-media-dash-table", table.GetAttribute("class") ?? string.Empty, StringComparison.Ordinal);

        var css = File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "wwwroot", "css", "zauber-components.css"));
        Assert.Contains(".zauber-media-dash-table th:first-child", css, StringComparison.Ordinal);
        Assert.Contains(".zauber-media-dash-table th:nth-child(2)", css, StringComparison.Ordinal);
    }

    [Fact]
    public void ZA1475_Empty_dashboards_hide_filter_toolbar()
    {
        // 1. MainContentDashboard (empty Recent activity)
        using (var ctx = new AdminTestContext())
        {
            ctx.Services.AddSingleton(Fake<IModalService>.Create((m, _) => throw new InvalidOperationException(m.Name)));
            ctx.Services.AddSingleton(Fake<IMembershipService>.Create((m, _) => m.Name switch
            {
                nameof(IMembershipService.GetCurrentUserAsync) => Task.FromResult<User?>(TestUser),
                _ => throw new InvalidOperationException(m.Name)
            }));
            ctx.Services.AddSingleton(Fake<IContentService>.Create((m, _) => m.Name switch
            {
                nameof(IContentService.GetDataGridContentAsync) => Task.FromResult(new DataGridResult<Content>()),
                nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(new PaginatedList<ContentType>()),
                _ => throw new InvalidOperationException(m.Name)
            }));
            var cut = ctx.Render<MainContentDashboard>();
            Assert.Empty(cut.FindAll(".zauber-list-search"));
        }

        // 2. MainMediaDashboard (empty)
        using (var ctx = new AdminTestContext())
        {
            ctx.Services.AddSingleton(Fake<IImageUrlGenerator>.Create((_, _) => "/media/t.jpg"));
            ctx.Services.AddSingleton(Fake<IDataService>.Create((m, _) => m.Name switch
            {
                nameof(IDataService.GetDataGridAsync) => Task.FromResult(new DataGridResult<Media>()),
                _ => throw new InvalidOperationException(m.Name)
            }));
            var cut = ctx.Render<MainMediaDashboard>();
            Assert.Empty(cut.FindAll(".zauber-list-search"));
        }

        // 3. MainStructureDashboard (empty)
        using (var ctx = new AdminTestContext())
        {
            ctx.Services.AddSingleton(Fake<IContentService>.Create((m, _) => m.Name switch
            {
                nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(new PaginatedList<ContentType>()),
                _ => throw new InvalidOperationException(m.Name)
            }));
            var cut = ctx.Render<MainStructureDashboard>();
            Assert.Empty(cut.FindAll(".zauber-list-search"));
        }

        // 4. LatestUsersDashboard (empty)
        using (var ctx = new AdminTestContext())
        {
            ctx.Services.AddSingleton(Fake<IMembershipService>.Create((m, _) => m.Name switch
            {
                nameof(IMembershipService.QueryUsersAsync) => Task.FromResult(new PaginatedList<User>()),
                _ => throw new InvalidOperationException(m.Name)
            }));
            var cut = ctx.Render<LatestUsersDashboard>();
            Assert.Empty(cut.FindAll(".zauber-list-search"));
        }
    }

    [Fact]
    public void ZA1477_MainStructureDashboard_MobileMeta_omits_dangling_separator_when_DateUpdated_is_null()
    {
        using var context = new AdminTestContext();
        context.Services.AddSingleton(Fake<IContentService>.Create((method, _) => method.Name switch
        {
            nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(new PaginatedList<ContentType>
            {
                TotalItems = 1,
                Items = [new ContentType { Id = Guid.NewGuid(), Name = "Undated", DateUpdated = null }]
            }),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var cut = context.Render<MainStructureDashboard>();
        var meta = cut.Find(".zauber-list-stack .zauber-list-meta").TextContent;
        Assert.DoesNotContain(" · ", meta, StringComparison.Ordinal);
        Assert.Equal("Content type", meta.Trim());
    }

    [Fact]
    public async Task ZA1477_MainMediaDashboard_BuildFilter_lowers_with_invariant_culture_under_Turkish_locale()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
            string? capturedFilter = null;
            using var context = new AdminTestContext();
            context.Services.AddSingleton(Fake<IImageUrlGenerator>.Create((_, _) => "/media/thumb.jpg"));
            context.Services.AddSingleton(Fake<IDataService>.Create((method, args) => method.Name switch
            {
                nameof(IDataService.GetDataGridAsync) => Capture((DataGridParameters<Media>)args![0]!),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));

            var cut = context.Render<MainMediaDashboard>();
            await cut.Find(".zauber-list-search input").InputAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "IMAGE" });
            cut.WaitForAssertion(() =>
            {
                Assert.NotNull(capturedFilter);
                Assert.Contains("\"image\"", capturedFilter, StringComparison.Ordinal);
                Assert.DoesNotContain(".ToLower())", capturedFilter, StringComparison.Ordinal);
            }, TimeSpan.FromSeconds(2));

            Task<DataGridResult<Media>> Capture(DataGridParameters<Media> p)
            {
                capturedFilter = p.Filter;
                return Task.FromResult(new DataGridResult<Media>
                {
                    Count = 1,
                    Items = [new Media { Id = Guid.NewGuid(), Name = "Image.jpg", MediaType = MediaType.Image, Url = "/media/i.jpg" }]
                });
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void ZA1477_UnpublishedContentList_mobile_renders_separate_time_element()
    {
        using var context = new AdminTestContext();
        var updated = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        context.Services.AddSingleton(Fake<IContentService>.Create((method, _) => method.Name switch
        {
            nameof(IContentService.GetDataGridContentAsync) => Task.FromResult(new DataGridResult<Content>
            {
                Count = 1,
                Items =
                [
                    new Content
                    {
                        Id = Guid.NewGuid(),
                        Name = "Draft Article",
                        Published = false,
                        DateUpdated = updated,
                        Parent = new Content { Name = "Journal" }
                    }
                ]
            }),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var cut = context.Render<UnpublishedContentList>();
        var mobileRow = cut.Find(".zauber-list-stack li");
        var time = mobileRow.QuerySelector("time");
        Assert.NotNull(time);
        Assert.False(string.IsNullOrWhiteSpace(time.GetAttribute("datetime")));
        var meta = mobileRow.QuerySelector(".zauber-list-meta")?.TextContent ?? string.Empty;
        Assert.Equal("Journal · Not published", meta.Trim());
    }

    [Fact]
    public void ZA1477_Dash_list_row_hover_uses_surface_hover_token()
    {
        var css = File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "wwwroot", "css", "zauber-components.css"));
        var match = System.Text.RegularExpressions.Regex.Match(css, @"\.zauber-dash-list\s*>\s*li:hover\s*\{(?<body>[^}]*)\}");
        Assert.True(match.Success);
        Assert.Contains("var(--zauber-color-surface-hover)", match.Groups["body"].Value, StringComparison.Ordinal);
    }

    [Fact]
    public void ZA1501_UnpublishedContentList_clears_panel_subtitle_when_load_fails()
    {
        using var context = new AdminTestContext();
        context.Services.AddScoped<Blazored.Modal.Services.IModalService, Blazored.Modal.Services.ModalService>();
        context.Services.AddSingleton(Fake<IContentService>.Create((method, _) => method.Name switch
        {
            nameof(IContentService.GetDataGridContentAsync) => Task.FromException<DataGridResult<Content>>(new InvalidOperationException("boom")),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var host = context.Render<Blazored.Modal.CascadingBlazoredModal>();
        var modalService = context.Services.GetRequiredService<Blazored.Modal.Services.IModalService>();
        host.InvokeAsync(() => ZauberCMS.Core.Extensions.DialogExtensions.OpenSidePanel<UnpublishedContentList>(
            modalService, "Unpublished content", "3 pages", "unpublished"));

        host.WaitForAssertion(() => Assert.NotEmpty(host.FindAll(".zauber-load-error")));
        Assert.Empty(host.FindAll(".zauber-panel-subtitle"));
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ZauberCMS.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("ZauberCMS.sln not found");
    }
}
