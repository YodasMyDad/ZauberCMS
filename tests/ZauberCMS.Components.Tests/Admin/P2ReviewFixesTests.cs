using Blazored.Modal;
using Blazored.Modal.Services;
using Bunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Radzen;
using ZauberCMS.Components.Admin.Layout;
using ZauberCMS.Components.ContextMenus;
using ZauberCMS.Components.Editors.Dialogs;
using ZauberCMS.Components.Tests.Accessibility;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Components.Trees;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Sections.Interfaces;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The defects the integrated P2 review found (1 Dec 2026, ZA-717 to ZA-730) that a component render shows; the
/// browser ones are in the admin's E2E tests. Some set the assemblies discovery scans (a static list), so the class
/// runs on its own.
/// </summary>
[Collection(ScannedAssembliesCollection.Name)]
public class P2ReviewFixesTests
{
    [Fact]
    public void ZA719_the_navigation_item_editor_s_content_picker_is_a_picker_without_row_actions()
    {
        using var context = new AdminTestContext();
        var opened = new List<(Type Component, ModalParameters Parameters)>();
        var modal = Fake<IModalService>.Create((method, args) =>
        {
            if (method.Name == nameof(IModalService.Show) && args is [string, ModalParameters parameters, ModalOptions])
            {
                opened.Add((method.GetGenericArguments()[0], parameters));
                return Fake<IModalReference>.Create((_, _) => null);
            }

            throw new InvalidOperationException($"{method.Name} was not expected");
        });

        var editor = context.Render<CascadingValue<IModalService>>(p => p
            .Add(c => c.Value, modal)
            .AddChildContent<NavigationItemEditor>());
        // Choose content: a labelled button on the URL row (R3.17, e09-d)
        editor.FindAll("button").Single(b => b.TextContent.Contains("Choose content", StringComparison.Ordinal)).Click();

        // Every other picker opens its tree without the "…" and "+" (ContentPickerProperty, the Move and Copy
        // dialogs): a picker's row offered Publish, and its "+" left the page
        var (component, parameters) = Assert.Single(opened);
        Assert.Equal(typeof(ContentTree), component);
        Assert.Contains(parameters, p => p is { Key: nameof(ContentTree.DisableContextMenu), Value: true });
    }

    [Fact]
    public async Task ZA728_a_script_that_loads_after_the_group_s_buttons_are_gone_is_disposed()
    {
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(P2ReviewFixesTests).Assembly]);
        try
        {
            var import = new TaskCompletionSource<IJSObjectReference>();
            var disposed = new TaskCompletionSource();
            var calls = 0;
            var module = Fake<IJSObjectReference>.Create((method, _) =>
            {
                if (method.Name == nameof(IAsyncDisposable.DisposeAsync))
                {
                    disposed.TrySetResult();
                    return ValueTask.CompletedTask;
                }

                calls++;
                return Activator.CreateInstance(method.ReturnType);
            });
            await using var provider = AdminRenderer.CreateServices(services =>
            {
                AdminRenderer.AddActionsMenuServices(services);
                services.AddSingleton(Fake<IJSRuntime>.Create((method, args) => args?[0] as string == "import"
                    ? new ValueTask<IJSObjectReference>(import.Task)
                    : Activator.CreateInstance(method.ReturnType)));
            });
            var renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
            await renderer.RenderAsync<SectionNavGroupActions>(new Dictionary<string, object?>
            {
                [nameof(SectionNavGroupActions.GroupAlias)] = TreeEmptyStateTests.SiteCreateProduct.GroupAliasOfIt,
                [nameof(SectionNavGroupActions.Name)] = "Products"
            });

            // "…" places its menu below the button: the script is still loading when the page goes
            var more = renderer.Elements().Single(e => e["data-zauber-group-action"] == "more");
            var click = renderer.RaiseAsync(more, "onclick", new MouseEventArgs());
            await renderer.DisposeAsync();
            import.SetResult(module);
            await click;

            // The module that came after is disposed, and nothing is asked of it
            await disposed.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
            Assert.Equal(0, calls);
        }
        finally
        {
            AssemblyManager.SetAssemblies(previous);
        }
    }

    [Fact]
    public void ZA721_a_plugin_s_head_action_that_throws_takes_the_navigation_not_the_whole_layout()
    {
        using var scan = new ScanTestAssembly();
        using var context = LayoutContext();

        var layout = RenderLayout(context, FailingShop.SectionAlias);

        // The page and the header stay; the navigation shows its error with Try again (Roadmap D32)
        layout.WaitForAssertion(() => Assert.Contains("The navigation could not be shown",
            layout.Find("#zauber-drawer").TextContent, StringComparison.Ordinal));
        Assert.Contains("The page", layout.Find("[role=main]").TextContent, StringComparison.Ordinal);
        Assert.NotEmpty(layout.FindAll(".rz-header .zauber-account-button"));
    }

    [Fact]
    public void ZA723_the_head_and_the_captions_show_the_same_groups()
    {
        using var scan = new ScanTestAssembly();
        using var context = LayoutContext();

        // The section has two nav groups, but the second's only item is not this user's: one group shows
        var layout = RenderLayout(context, TwoGroupShop.SectionAlias);

        layout.WaitForAssertion(() =>
        {
            var sidebar = layout.Find("#zauber-drawer");
            Assert.Single(sidebar.QuerySelectorAll(".zauber-nav-group"));
            // The head has the one group's "…" and "+", as a section with one group has them
            Assert.Single(sidebar.QuerySelectorAll(".zauber-sidebar-head [data-zauber-group-action=more]"));
            // Its caption repeats the section's name: for screen readers only, with no actions of its own
            Assert.Empty(sidebar.QuerySelectorAll(".zauber-group-head"));
            Assert.Empty(sidebar.QuerySelectorAll(".zauber-nav-group [data-zauber-group-action]"));
        });
    }

    [Fact]
    public void ZA729_try_again_in_the_header_shows_the_drawer_s_sections_too()
    {
        using var scan = new ScanTestAssembly();
        var down = true;
        using var context = LayoutContext(() => down
            ? Task.FromException<IReadOnlyList<ISection>>(new InvalidOperationException("Database is down"))
            : null);

        var layout = RenderLayout(context, TwoGroupShop.SectionAlias);
        var failed = "The sections could not be shown";
        layout.WaitForAssertion(() =>
        {
            Assert.Contains(failed, layout.Find(".rz-header nav").TextContent, StringComparison.Ordinal);
            Assert.Contains(failed, layout.Find("#zauber-drawer nav").TextContent, StringComparison.Ordinal);
        });

        // The roles can be read again: the header's Try again shows the sections in the header and in the drawer
        down = false;
        layout.Find(".rz-header nav [role=alert] button").Click();

        layout.WaitForAssertion(() =>
        {
            Assert.Equal(["Shop", "Orders"], layout.FindAll(".rz-header nav a").Select(a => a.TextContent.Trim()));
            Assert.Equal(2, layout.FindAll("#zauber-drawer nav a").Count);
            Assert.Empty(layout.FindAll("nav [role=alert]"));
        });
    }

    [Fact]
    public async Task ZA735_at_768_and_below_the_account_menu_has_the_appearance_item_by_the_layout_s_breakpoint()
    {
        using var scan = new ScanTestAssembly();
        using var context = LayoutContext();
        var layout = RenderLayout(context, TwoGroupShop.SectionAlias);

        // The layout's media query says the window is narrow; the button's own script says nothing (not loaded yet,
        // or failed): the header hides its appearance button there, so the menu must have it
        var query = layout.FindComponent<Radzen.Blazor.RadzenMediaQuery>();
        await layout.InvokeAsync(() => query.Instance.Change.InvokeAsync(true));
        layout.Find(".rz-header [data-zauber-profile]").Click();

        layout.WaitForAssertion(() => Assert.Equal(["Switch to dark theme", "Your account", "Sign out"],
            layout.FindAll(".zauber-account-menu .rz-navigation-item-text").Select(e => e.TextContent.Trim())));
    }

    private static AdminTestContext LayoutContext(Func<Task<IReadOnlyList<ISection>>?>? readSections = null)
    {
        var context = new AdminTestContext();
        AdminRenderer.AddActionsMenuServices(context.Services);
        context.Services.AddBlazoredModal();
        context.Services.AddRadzenCookieThemeService(_ => { });
        context.Services.AddOptions();
        context.Services.AddSingleton<IErrorBoundaryLogger, IgnoredErrors>();
        // An administrator, who is not in the role a plugin's nav item asks for
        var authorization = context.AddAuthorization();
        authorization.SetAuthorized("admin");
        authorization.SetRoles(ZauberCMS.Core.Constants.Roles.AdminRoleName);
        IReadOnlyList<ISection> sections = [new FailingShop(), new TwoGroupShop()];
        context.Services.AddSingleton(Fake<IBackOfficeAccessService>.Create((method, _) => method.Name switch
        {
            nameof(IBackOfficeAccessService.GetAllSections) => sections,
            nameof(IBackOfficeAccessService.GetSectionsAsync) => readSections?.Invoke() ?? Task.FromResult(sections),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        return context;
    }

    private static IRenderedComponent<SectionLayout> RenderLayout(AdminTestContext context, string sectionAlias) =>
        context.Render<SectionLayout>(p => p.Add(l => l.Body, (RenderFragment)(builder =>
        {
            builder.OpenComponent<SectionPage>(0);
            builder.AddComponentParameter(1, nameof(SectionPage.SectionAlias), sectionAlias);
            builder.CloseComponent();
        })));

    /// <summary>Only this assembly's extensions are discovered while it lives.</summary>
    private sealed class ScanTestAssembly : IDisposable
    {
        private readonly System.Reflection.Assembly?[] _previous = AssemblyManager.Assemblies.ToArray();

        public ScanTestAssembly() => AssemblyManager.SetAssemblies([typeof(P2ReviewFixesTests).Assembly]);

        public void Dispose() => AssemblyManager.SetAssemblies(_previous);
    }

    private sealed class IgnoredErrors : IErrorBoundaryLogger
    {
        public ValueTask LogErrorAsync(Exception exception) => ValueTask.CompletedTask;
    }

    /// <summary>A section's page: it tells the layout which section it is in, as the admin's pages do.</summary>
    public sealed class SectionPage : ComponentBase
    {
        [Parameter] public string SectionAlias { get; set; } = string.Empty;
        [CascadingParameter] public SectionLayout? Layout { get; set; }

        protected override void OnInitialized() => Layout?.SetSection(SectionAlias);

        protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, "The page");
    }

    // ---- A plugin's section with one nav group, whose action throws on its SortOrder (ZA-721) ----
    public sealed class FailingShop : ISection
    {
        public const string SectionAlias = "za721-shop";
        public string Name => "Shop";
        public string Alias => SectionAlias;
        public string IndexUrl => "/admin/za721";
        public int SortOrder => 50;
    }

    public sealed class FailingShopGroup : ISectionNavGroup
    {
        public const string GroupAlias = "za721-products";
        public string Heading => "Products";
        public string Alias => GroupAlias;
        public int SortOrder => 1;
        public string SectionAlias => FailingShop.SectionAlias;
    }

    public sealed class FailingShopNav : NavItem
    {
        public override string SectionNavGroupAlias => FailingShopGroup.GroupAlias;
    }

    public sealed class FailingShopAction : GroupAction
    {
        public override string SectionNavGroupAlias => FailingShopGroup.GroupAlias;
        public override int SortOrder => throw new InvalidOperationException("The plugin's settings could not be read");
    }

    // ---- A plugin's section with two nav groups, the second's only item for another role (ZA-723) ----
    public sealed class TwoGroupShop : ISection
    {
        public const string SectionAlias = "za723-orders";
        public string Name => "Orders";
        public string Alias => SectionAlias;
        public string IndexUrl => "/admin/za723";
        public int SortOrder => 51;
    }

    public sealed class OrdersGroup : ISectionNavGroup
    {
        public const string GroupAlias = "za723-orders";
        public string Heading => "Orders";
        public string Alias => GroupAlias;
        public int SortOrder => 1;
        public string SectionAlias => TwoGroupShop.SectionAlias;
    }

    public sealed class RefundsGroup : ISectionNavGroup
    {
        public const string GroupAlias = "za723-refunds";
        public string Heading => "Refunds";
        public string Alias => GroupAlias;
        public int SortOrder => 2;
        public string SectionAlias => TwoGroupShop.SectionAlias;
    }

    public sealed class OrdersNav : NavItem
    {
        public override string SectionNavGroupAlias => OrdersGroup.GroupAlias;
    }

    [Authorize(Roles = "Refunds team")]
    public sealed class RefundsNav : NavItem
    {
        public override string SectionNavGroupAlias => RefundsGroup.GroupAlias;
    }

    public sealed class OrdersAction : GroupAction
    {
        public override string SectionNavGroupAlias => OrdersGroup.GroupAlias;
    }

    public sealed class RefundsAction : GroupAction
    {
        public override string SectionNavGroupAlias => RefundsGroup.GroupAlias;
    }

    public abstract class NavItem : ComponentBase, ISectionNav
    {
        public int SortOrder => 1;
        public abstract string SectionNavGroupAlias { get; }

        protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, GetType().Name);

        public void Dispose()
        {
        }
    }

    public abstract class GroupAction : ISectionNavGroupAction
    {
        public string Text => "Create";
        public string Icon => "add";
        public string IconColor => string.Empty;
        public abstract string SectionNavGroupAlias { get; }
        public virtual int SortOrder => 1;
        public ContextMenuGroup Group => ContextMenuGroup.Create;

        public Task ContextMenuAction(MenuItemEventArgs e, NavigationManager navigationManager,
            ContextMenuService contextMenuService, IModalService modalService) => Task.CompletedTask;
    }
}
