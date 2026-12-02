using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Radzen;
using ZauberCMS.Components.Admin.Layout;
using ZauberCMS.Components.Admin.StructureSection.Dialogs;
using ZauberCMS.Components.Tests.Accessibility;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Shared;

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
}
