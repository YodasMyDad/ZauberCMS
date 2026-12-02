using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Admin.E2E.Dashboards;

/// <summary>
/// Content dashboard (R8.2, C01), Unpublished content panel (C13), and ZA-713 (unique landmarks on C01).
/// Uses <see cref="TreeDataChangesCollection"/> because <see cref="Unpublished_count_is_not_capped_at_100"/>
/// temporarily creates and deletes 105 draft pages.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class ContentDashboardTests(AdminSite site)
{
    [Fact]
    public async Task ZA713_content_dashboard_has_unique_landmarks()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await AdminPage.WaitForLoadedAsync(page);

        var violations = await AxeReport.RunRulesAsync(page, "landmark-unique");
        Assert.Empty(violations);
    }

    [Fact]
    public async Task ZA1470_activity_cards_are_two_columns_at_1440_and_stacked_at_768_and_390()
    {
        // Desktop 1440px: Your activity and Recent activity sit side by side (RV-530, s08-a, guide §7.7)
        await using (var desktop = await site.NewContextAsync(width: 1440, height: 900))
        {
            var page = await desktop.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/content");
            await AdminPage.WaitForLoadedAsync(page);

            var yourBox = await page.Locator("[data-zauber-your-activity]").BoundingBoxAsync();
            var recentBox = await page.Locator("[data-zauber-recent-activity]").BoundingBoxAsync();
            Assert.NotNull(yourBox);
            Assert.NotNull(recentBox);
            Assert.True(Math.Abs(yourBox.Y - recentBox.Y) < 4, $"Expected side-by-side top alignment at 1440px, got Y={yourBox.Y} vs {recentBox.Y}");
            Assert.True(recentBox.X >= yourBox.X + yourBox.Width, $"Expected non-overlapping columns at 1440px, got X={yourBox.X}+{yourBox.Width} vs {recentBox.X}");
        }

        // Tablet 768px and mobile 390px: stacked in one column (s08-c)
        foreach (var width in new[] { 768, 390 })
        {
            await using var narrow = await site.NewContextAsync(width: width, height: 900);
            var page = await narrow.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/content");
            await AdminPage.WaitForLoadedAsync(page);

            var yourBox = await page.Locator("[data-zauber-your-activity]").BoundingBoxAsync();
            var recentBox = await page.Locator("[data-zauber-recent-activity]").BoundingBoxAsync();
            Assert.NotNull(yourBox);
            Assert.NotNull(recentBox);
            Assert.True(Math.Abs(yourBox.X - recentBox.X) < 4, $"Expected single-column X alignment at {width}px, got X={yourBox.X} vs {recentBox.X}");
            Assert.True(recentBox.Y >= yourBox.Y + yourBox.Height, $"Expected Recent activity below Your activity at {width}px");
        }
    }

    [Fact]
    public async Task Your_activity_opens_the_page()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await AdminPage.WaitForLoadedAsync(page);

        // No tab strip on Content (single dashboard, RV-45)
        await Assertions.Expect(page.Locator(".zauber-ws-tabs")).ToHaveCountAsync(0);

        // Welcome card shows "Welcome, Ada Admin"
        await Assertions.Expect(page.Locator(".zauber-dash-welcome h2")).ToHaveTextAsync($"Welcome, {SampleSite.AdminName}");

        var firstLink = page.Locator("[data-zauber-your-activity] .zauber-dash-row-name").First;
        await Assertions.Expect(firstLink).ToBeVisibleAsync();
        var href = await firstLink.GetAttributeAsync("href");
        Assert.False(string.IsNullOrWhiteSpace(href));

        await firstLink.ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => url.Contains("/admin/content/updatecontent/", StringComparison.OrdinalIgnoreCase));
        await AdminPage.WaitForLoadedAsync(page);
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task Your_activity_shows_parent_and_status()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await AdminPage.WaitForLoadedAsync(page);

        // Expand once if needed so we see child pages with parents too
        var yourCard = page.Locator("[data-zauber-your-activity]");
        await Assertions.Expect(yourCard.Locator(".zauber-dash-list > li")).ToHaveCountAsync(5);
        var showMore = yourCard.GetByRole(AriaRole.Button, new() { Name = "Show more" });
        if (await showMore.IsVisibleAsync())
        {
            await showMore.ClickAsync();
            await Assertions.Expect(yourCard.Locator(".zauber-dash-list > li")).ToHaveCountAsync(10);
        }

        // Each row's meta line shows either "Parent · Status" (child page) or "Status" (root page)
        var metas = await yourCard.Locator(".zauber-dash-row-meta").AllTextContentsAsync();
        Assert.NotEmpty(metas);
        Assert.Contains(metas, m => m.Contains(" · ", StringComparison.Ordinal) &&
            (m.Contains("Published", StringComparison.Ordinal) || m.Contains("Not published", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task Unpublished_panel_lists_drafts()
    {
        await using var context = await site.NewContextAsync(width: 1440, height: 900);
        var page = await context.NewPageAsync();
        await AdminPage.GotoAsync(page, "/admin/content");
        await AdminPage.WaitForLoadedAsync(page);

        // Unpublished card has "Show the list" button opening C13 side panel
        var card = page.Locator("[data-zauber-unpublished-card]");
        await Assertions.Expect(card).ToBeVisibleAsync();
        await card.GetByRole(AriaRole.Button, new() { Name = "Show the list" }).ClickAsync();

        var dialog = page.Locator("[role=\"dialog\"]").Last;
        await Assertions.Expect(dialog).ToBeVisibleAsync();
        await Assertions.Expect(dialog.Locator(".zauber-unpub-link").First).ToBeVisibleAsync();

        // Clicking a draft name opens the page and closes the panel
        var firstDraft = dialog.Locator(".zauber-unpub-link").First;
        await firstDraft.ClickAsync();
        await AdminPage.WaitForUrlAsync(page, url => url.Contains("/admin/content/updatecontent/", StringComparison.OrdinalIgnoreCase));
        await Assertions.Expect(page.Locator("[role=\"dialog\"]")).ToHaveCountAsync(0);
        await AdminPage.AssertNoErrorAsync(page);
    }

    [Fact]
    public async Task Unpublished_count_is_not_capped_at_100()
    {
        var ct = TestContext.Current.CancellationToken;
        var createdIds = new List<Guid>();
        try
        {
            using (var scope = site.Services.CreateScope())
            {
                var contentService = scope.ServiceProvider.GetRequiredService<IContentService>();
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
                var currentUserAccessor = scope.ServiceProvider.GetRequiredService<ICurrentUserAccessor>();
                var admin = await userManager.FindByEmailAsync(SampleSite.AdminEmail);
                Assert.NotNull(admin);
                var principal = new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, admin.Id.ToString()),
                    new Claim(ClaimTypes.Name, admin.UserName ?? SampleSite.AdminEmail),
                    new Claim(ClaimTypes.Role, Constants.Roles.AdminRoleName)
                ], "Test"));

                using (currentUserAccessor.RunAs(principal))
                {
                    for (var i = 1; i <= 105; i++)
                    {
                        var draft = new ContentItem
                        {
                            Name = $"Bulk draft {i:000}",
                            ContentTypeId = site.Data.ContentPageTypeId,
                            ParentId = site.Data.LegalId,
                            Published = false
                        };
                        var saved = await contentService.SaveContentAsync(new SaveContentParameters { Content = draft }, ct);
                        Assert.True(saved.Success);
                        createdIds.Add(saved.Entity!.Id);
                    }
                }
            }

            await using var context = await site.NewContextAsync(width: 1440, height: 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/content");
            await AdminPage.WaitForLoadedAsync(page);

            // Real total count > 100 (proving the 100-item cap bug is gone!)
            var countLine = await page.Locator("[data-zauber-unpublished-card] .zauber-help").TextContentAsync();
            Assert.NotNull(countLine);
            var numberMatch = System.Text.RegularExpressions.Regex.Match(countLine, @"\d+");
            Assert.True(numberMatch.Success, $"Expected count in '{countLine}'");
            var count = int.Parse(numberMatch.Value, System.Globalization.CultureInfo.InvariantCulture);
            Assert.True(count >= 105, $"Expected unpublished count >= 105, got {count} ('{countLine}')");

            // C13 panel pages at 50 per page and shows pager when > 50
            await page.Locator("[data-zauber-unpublished-card]").GetByRole(AriaRole.Button, new() { Name = "Show the list" }).ClickAsync();
            var dialog = page.Locator("[role=\"dialog\"]").Last;
            await Assertions.Expect(dialog.Locator(".zauber-list-wide tbody tr")).ToHaveCountAsync(50);
            await Assertions.Expect(dialog.Locator(".zauber-list-pager")).ToBeVisibleAsync();

            var axe = await AxeReport.RunRulesAsync(page, "landmark-unique");
            Assert.Empty(axe);
        }
        finally
        {
            if (createdIds.Count > 0)
            {
                using var scope = site.Services.CreateScope();
                var contentService = scope.ServiceProvider.GetRequiredService<IContentService>();
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
                var currentUserAccessor = scope.ServiceProvider.GetRequiredService<ICurrentUserAccessor>();
                var admin = await userManager.FindByEmailAsync(SampleSite.AdminEmail);
                if (admin != null)
                {
                    var principal = new ClaimsPrincipal(new ClaimsIdentity(
                    [
                        new Claim(ClaimTypes.NameIdentifier, admin.Id.ToString()),
                        new Claim(ClaimTypes.Name, admin.UserName ?? SampleSite.AdminEmail),
                        new Claim(ClaimTypes.Role, Constants.Roles.AdminRoleName)
                    ], "Test"));
                    using (currentUserAccessor.RunAs(principal))
                    {
                        foreach (var id in createdIds)
                        {
                            await contentService.DeleteContentAsync(new DeleteContentParameters { ContentId = id, MoveToRecycleBin = false }, ct);
                        }
                    }
                }
            }
        }
    }
}
