using System.Security.Claims;
using Blazored.Modal.Services;
using Bunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Radzen;
using ImageResize.Core.Configuration;
using ZauberCMS.Components.Admin.Dashboards;
using ZauberCMS.Components.Admin.Layout;
using ZauberCMS.Components.Admin.StructureSection.Dialogs;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Shared;
using ZauberCMS.Components.Tests.Accessibility;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// R8.2 (RV-45): <see cref="SectionDashboards"/> draws a tab strip only when a section has two or more dashboards,
/// and never wraps <c>RadzenTabs</c> in an <c>AdminBox</c>. Also verifies R8.1 closed-section links render as text.
/// </summary>
[Collection(ScannedAssembliesCollection.Name)]
public class SectionDashboardsTests
{
    public sealed class SoloDashboard : ComponentBase, ISectionDashboard
    {
        public string TabName => "Solo tab";
        public int SortOrder => 0;
        public string SectionAlias => "SoloTestSection";
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "p");
            builder.AddAttribute(1, "class", "solo-dashboard-marker");
            builder.AddContent(2, "Solo body");
            builder.CloseElement();
        }
    }

    public sealed class FirstPairDashboard : ComponentBase, ISectionDashboard
    {
        public string TabName => "First tab";
        public int SortOrder => 0;
        public string SectionAlias => "PairTestSection";
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "p");
            builder.AddContent(1, "First body");
            builder.CloseElement();
        }
    }

    public sealed class SecondPairDashboard : ComponentBase, ISectionDashboard
    {
        public string TabName => "Second tab";
        public int SortOrder => 1;
        public string SectionAlias => "PairTestSection";
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "p");
            builder.AddContent(1, "Second body");
            builder.CloseElement();
        }
    }

    private sealed class FixedAuthStateProvider(ClaimsPrincipal user) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(user));
    }

    private sealed class PendingAuthStateProvider(Task<AuthenticationState> task) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() => task;
    }

    private static void AddDashboardServices(IServiceCollection services)
    {
        services.AddRadzenComponents();
        services.AddAuthorizationCore();
        services.AddSingleton<AuthenticationStateProvider>(new FixedAuthStateProvider(new ClaimsPrincipal(new ClaimsIdentity())));
        services.AddSingleton<ExtensionManager>();
    }

    [Fact]
    public async Task One_dashboard_has_no_tab_strip()
    {
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(SectionDashboardsTests).Assembly]);
        try
        {
            var html = await AdminRenderer.RenderAsync<SectionDashboards>(AddDashboardServices,
                new Dictionary<string, object?>
                {
                    [nameof(SectionDashboards.SectionAlias)] = "SoloTestSection",
                    [nameof(SectionDashboards.Title)] = "Solo",
                    [nameof(SectionDashboards.Icon)] = "article"
                });

            // Renders the dashboard directly under the header with no tablist and no wrapping AdminBox
            Assert.Contains("Solo body", html, StringComparison.Ordinal);
            Assert.DoesNotContain("role=\"tablist\"", html, StringComparison.Ordinal);
            Assert.DoesNotContain("zauber-ws-tabs", html, StringComparison.Ordinal);
            Assert.DoesNotContain("Solo tab", html, StringComparison.Ordinal);
        }
        finally
        {
            AssemblyManager.SetAssemblies(previous);
        }
    }

    [Fact]
    public async Task Two_dashboards_render_header_tabs_without_wrapping_box()
    {
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(SectionDashboardsTests).Assembly]);
        try
        {
            var html = await AdminRenderer.RenderAsync<SectionDashboards>(AddDashboardServices,
                new Dictionary<string, object?>
                {
                    [nameof(SectionDashboards.SectionAlias)] = "PairTestSection",
                    [nameof(SectionDashboards.Title)] = "Pair",
                    [nameof(SectionDashboards.Icon)] = "account_tree"
                });

            Assert.Contains("zauber-ws-tabs", html, StringComparison.Ordinal);
            Assert.Contains("role=\"tablist\"", html, StringComparison.Ordinal);
            Assert.Contains("First tab", html, StringComparison.Ordinal);
            Assert.Contains("Second tab", html, StringComparison.Ordinal);
            Assert.Contains("First body", html, StringComparison.Ordinal);
            Assert.DoesNotContain("zauber-box", html, StringComparison.Ordinal);
        }
        finally
        {
            AssemblyManager.SetAssemblies(previous);
        }
    }

    [Fact]
    public async Task Closed_section_pages_in_delete_refusal_render_as_plain_text()
    {
        var usagePage = new ContentTypeUsagePage(Guid.NewGuid(), "Secret Page", "/secret", Guid.NewGuid(), ContentTypeUsageState.Live);
        var html = await AdminRenderer.RenderAsync<ContentTypeDeleteRefusal>(services =>
        {
            services.AddRadzenComponents();
            services.AddSingleton<AuthenticationStateProvider>(new FixedAuthStateProvider(new ClaimsPrincipal(new ClaimsIdentity())));
            services.AddSingleton(Fake<IBackOfficeAccessService>.Create((method, _) => method.Name switch
            {
                nameof(IBackOfficeAccessService.CanOpenSectionAsync) => Task.FromResult(false),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));
        }, new Dictionary<string, object?>
        {
            [nameof(ContentTypeDeleteRefusal.Pages)] = new List<ContentTypeUsagePage> { usagePage },
            [nameof(ContentTypeDeleteRefusal.ListLabel)] = "Pages"
        });

        Assert.Contains("Secret Page", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<a ", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ZA1474_ContentTypeDeleteRefusal_hides_links_while_section_check_is_pending()
    {
        using var context = new AdminTestContext();
        var tcs = new TaskCompletionSource<bool>();
        context.Services.AddSingleton<AuthenticationStateProvider>(new FixedAuthStateProvider(new ClaimsPrincipal(new ClaimsIdentity())));
        context.Services.AddSingleton(Fake<IBackOfficeAccessService>.Create((method, _) => method.Name switch
        {
            nameof(IBackOfficeAccessService.CanOpenSectionAsync) => tcs.Task,
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var usagePage = new ContentTypeUsagePage(Guid.NewGuid(), "Pending Page", "/pending", Guid.NewGuid(), ContentTypeUsageState.Live);
        var cut = context.Render<ContentTypeDeleteRefusal>(p => p
            .Add(c => c.Pages, [usagePage])
            .Add(c => c.ListLabel, "Pages"));

        // Must NOT flash a clickable <a> link before CanOpenSectionAsync resolves
        Assert.Empty(cut.FindAll("a"));

        tcs.SetResult(true);
        await Task.Yield();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("a")));
    }

    [Fact]
    public async Task ZA1474_ContentPickerProperty_hides_Open_while_section_check_is_pending()
    {
        using var context = new AdminTestContext();
        var tcs = new TaskCompletionSource<bool>();
        context.Services.AddSingleton<AuthenticationStateProvider>(new FixedAuthStateProvider(new ClaimsPrincipal(new ClaimsIdentity())));
        context.Services.AddSingleton(Fake<IBackOfficeAccessService>.Create((method, _) => method.Name switch
        {
            nameof(IBackOfficeAccessService.CanOpenSectionAsync) => tcs.Task,
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        context.Services.AddSingleton(Fake<IContentService>.Create((method, _) => method.Name switch
        {
            nameof(IContentService.QueryContentAsync) => Task.FromResult(new PaginatedList<Content>()),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var cut = context.Render<ContentPickerProperty>();
        Assert.Null(cut.FindComponent<PickedItemList<Content>>().Instance.Open);

        tcs.SetResult(true);
        await Task.Yield();
        cut.WaitForAssertion(() => Assert.NotNull(cut.FindComponent<PickedItemList<Content>>().Instance.Open));
    }

    [Fact]
    public async Task ZA1474_MediaPickerProperty_hides_Open_while_section_check_is_pending()
    {
        using var context = new AdminTestContext();
        var tcs = new TaskCompletionSource<bool>();
        context.Services.AddSingleton<AuthenticationStateProvider>(new FixedAuthStateProvider(new ClaimsPrincipal(new ClaimsIdentity())));
        context.Services.AddSingleton(Fake<IBackOfficeAccessService>.Create((method, _) => method.Name switch
        {
            nameof(IBackOfficeAccessService.CanOpenSectionAsync) => tcs.Task,
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        context.Services.AddSingleton(Options.Create(new ImageResizeOptions()));
        context.Services.AddSingleton(Fake<IImageUrlGenerator>.Create((_, _) => "/media/t.jpg"));
        context.Services.AddSingleton(Fake<IMediaService>.Create((method, _) => method.Name switch
        {
            nameof(IMediaService.QueryMediaAsync) => Task.FromResult(new PaginatedList<Media>()),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var cut = context.Render<MediaPickerProperty>();
        Assert.Null(cut.FindComponent<PickedItemList<Media>>().Instance.Open);

        tcs.SetResult(true);
        await Task.Yield();
        cut.WaitForAssertion(() => Assert.NotNull(cut.FindComponent<PickedItemList<Media>>().Instance.Open));
    }

    [Fact]
    public async Task ZA1476_SectionDashboards_does_not_flash_EmptyContent_while_auth_is_pending()
    {
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(SectionDashboardsTests).Assembly]);
        try
        {
            using var context = new AdminTestContext();
            var authTcs = new TaskCompletionSource<AuthenticationState>();
            context.Services.AddAuthorizationCore();
            context.Services.AddSingleton<AuthenticationStateProvider>(new PendingAuthStateProvider(authTcs.Task));
            context.Services.AddSingleton<ExtensionManager>();

            RenderFragment empty = b =>
            {
                b.OpenElement(0, "p");
                b.AddAttribute(1, "class", "empty-marker");
                b.AddContent(2, "Choose a setting");
                b.CloseElement();
            };

            var cut = context.Render<SectionDashboards>(p => p
                .Add(s => s.SectionAlias, "NoDashboardsSection")
                .Add(s => s.Title, "Settings")
                .Add(s => s.EmptyContent, empty));

            // Must NOT flash EmptyContent before OnInitializedAsync finishes
            Assert.Empty(cut.FindAll(".empty-marker"));

            authTcs.SetResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));
            await Task.Yield();
            cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".empty-marker")));
        }
        finally
        {
            AssemblyManager.SetAssemblies(previous);
        }
    }

    [Fact]
    public void ZA1478_MediaPickerProperty_omits_Open_button_when_Media_section_is_closed()
    {
        using var context = new AdminTestContext();
        var mediaId = Guid.NewGuid();
        context.Services.AddSingleton<AuthenticationStateProvider>(new FixedAuthStateProvider(new ClaimsPrincipal(new ClaimsIdentity())));
        context.Services.AddSingleton(Fake<IBackOfficeAccessService>.Create((method, _) => method.Name switch
        {
            nameof(IBackOfficeAccessService.CanOpenSectionAsync) => Task.FromResult(false),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        context.Services.AddSingleton(Options.Create(new ImageResizeOptions()));
        context.Services.AddSingleton(Fake<IImageUrlGenerator>.Create((_, _) => "/media/thumb.jpg"));
        context.Services.AddSingleton(Fake<IMediaService>.Create((method, _) => method.Name switch
        {
            nameof(IMediaService.QueryMediaAsync) => Task.FromResult(new PaginatedList<Media>
            {
                TotalItems = 1,
                Items = [new Media { Id = mediaId, Name = "Hero Banner", MediaType = MediaType.Image, Url = "/media/hero.jpg" }]
            }),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var cut = context.Render<MediaPickerProperty>(p => p.Add(c => c.Value, $"[\"{mediaId}\"]"));
        Assert.Contains("Hero Banner", cut.Markup, StringComparison.Ordinal);
        Assert.Null(cut.FindComponent<PickedItemList<Media>>().Instance.Open);
        Assert.DoesNotContain("open_in_new", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void ZA1478_ContentPickerProperty_omits_Open_button_when_Content_section_is_closed()
    {
        using var context = new AdminTestContext();
        var contentId = Guid.NewGuid();
        context.Services.AddSingleton<AuthenticationStateProvider>(new FixedAuthStateProvider(new ClaimsPrincipal(new ClaimsIdentity())));
        context.Services.AddSingleton(Fake<IBackOfficeAccessService>.Create((method, _) => method.Name switch
        {
            nameof(IBackOfficeAccessService.CanOpenSectionAsync) => Task.FromResult(false),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        context.Services.AddSingleton(Fake<IContentService>.Create((method, _) => method.Name switch
        {
            nameof(IContentService.QueryContentAsync) => Task.FromResult(new PaginatedList<Content>
            {
                TotalItems = 1,
                Items = [new Content { Id = contentId, Name = "About Us", Url = "about-us", Published = true }]
            }),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var cut = context.Render<ContentPickerProperty>(p => p.Add(c => c.Value, $"[\"{contentId}\"]"));
        Assert.Contains("About Us", cut.Markup, StringComparison.Ordinal);
        Assert.Null(cut.FindComponent<PickedItemList<Content>>().Instance.Open);
        Assert.DoesNotContain("open_in_new", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void ZA1478_MainContentDashboard_omits_GoToStructure_and_shows_restricted_help_when_Structure_is_closed()
    {
        using var context = new AdminTestContext();
        context.Services.AddSingleton<AuthenticationStateProvider>(new FixedAuthStateProvider(new ClaimsPrincipal(new ClaimsIdentity())));
        context.Services.AddSingleton(Fake<IBackOfficeAccessService>.Create((method, _) => method.Name switch
        {
            nameof(IBackOfficeAccessService.CanOpenSectionAsync) => Task.FromResult(false),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        context.Services.AddSingleton(Fake<IModalService>.Create((method, _) =>
            throw new InvalidOperationException($"{method.Name} was not expected")));
        context.Services.AddSingleton(Fake<IMembershipService>.Create((method, _) => method.Name switch
        {
            nameof(IMembershipService.GetCurrentUserAsync) => Task.FromResult<User?>(null),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        context.Services.AddSingleton(Fake<IContentService>.Create((method, _) => method.Name switch
        {
            nameof(IContentService.GetDataGridContentAsync) => Task.FromResult(new DataGridResult<Content>()),
            nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(new PaginatedList<ContentType>()),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var cut = context.Render<MainContentDashboard>();
        var landing = cut.Find(".zauber-dash-landing");
        Assert.DoesNotContain("Go to Structure", landing.TextContent, StringComparison.Ordinal);
        Assert.Empty(landing.QuerySelectorAll("button"));
        Assert.Contains("administrator", landing.TextContent, StringComparison.OrdinalIgnoreCase);
    }
}
