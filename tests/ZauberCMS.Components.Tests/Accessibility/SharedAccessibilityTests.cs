using System.Globalization;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Radzen.Blazor;
using ZauberCMS.Components.Admin;
using ZauberCMS.Components.Controllers;
using ZauberCMS.Components.Shared;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Accessibility;

/// <summary>
/// The shared building blocks carry the accessibility rules, so the screens built on them do (Roadmap D151–D153,
/// ZA-128), and the trees' "Show more" row is in the admin's language (ZA-270).
/// </summary>
public class SharedAccessibilityTests
{
    [Fact]
    public async Task An_icon_button_is_named_and_titled_by_its_label()
    {
        var html = await AdminRenderer.RenderAsync<IconButton>(_ => { }, new Dictionary<string, object?>
        {
            [nameof(IconButton.Icon)] = "delete",
            [nameof(IconButton.Label)] = "Remove Home",
            ["class"] = "rz-border-radius-10"
        });

        Assert.Contains("<button", html);
        Assert.Contains("aria-label=\"Remove Home\"", html);
        Assert.Contains("title=\"Remove Home\"", html);
        Assert.Contains("rz-border-radius-10", html);
    }

    [Fact]
    public async Task A_tree_button_with_an_address_is_a_link_under_the_path_base()
    {
        var html = await AdminRenderer.RenderAsync<TreeButton>(_ => { }, new Dictionary<string, object?>
        {
            [nameof(TreeButton.Icon)] = "settings",
            [nameof(TreeButton.Name)] = "Global Settings",
            [nameof(TreeButton.Url)] = "/admin/settings/globalsettings"
        });

        Assert.Contains("<a href=\"/admin/settings/globalsettings\"", html);
        Assert.DoesNotContain("<div class=\"rz-treenode-content\"", html);
        Assert.Contains("aria-hidden=\"true\"", html); // the icon's name is not read out
        Assert.Contains("Global Settings", html);
    }

    [Fact]
    public async Task A_tree_button_with_a_click_handler_is_a_button()
    {
        var html = await AdminRenderer.RenderAsync<TreeButton>(_ => { }, new Dictionary<string, object?>
        {
            [nameof(TreeButton.Icon)] = "start",
            [nameof(TreeButton.Name)] = "Move to the root",
            [nameof(TreeButton.OnClick)] = EventCallback.Factory.Create<Microsoft.AspNetCore.Components.Web.MouseEventArgs>(new object(), () => { })
        });

        Assert.Contains("<button type=\"button\"", html);
        Assert.DoesNotContain("<a ", html);
    }

    [Fact]
    public async Task A_property_name_labels_the_input_it_is_for_and_its_description_has_an_id()
    {
        var html = await AdminRenderer.RenderAsync<PropertyInfo>(_ => { }, new Dictionary<string, object?>
        {
            [nameof(PropertyInfo.Name)] = "Site name",
            [nameof(PropertyInfo.Description)] = "Shown in the title",
            [nameof(PropertyInfo.For)] = "globalSettingsSiteName",
            [nameof(PropertyInfo.DescriptionId)] = "globalSettingsSiteNameHelp"
        });

        Assert.Contains("for=\"globalSettingsSiteName\"", html);
        Assert.Contains("id=\"globalSettingsSiteNameHelp\"", html);
    }

    [Fact]
    public async Task A_property_editor_is_a_group_named_by_its_property()
    {
        var html = await AdminRenderer.RenderAsync<DynamicContentProperty>(_ => { }, new Dictionary<string, object?>
        {
            [nameof(DynamicContentProperty.ComponentType)] = typeof(EmptyEditor),
            [nameof(DynamicContentProperty.PropertyName)] = "Page title"
        });

        Assert.Contains("role=\"group\" aria-label=\"Page title\"", html);
    }

    [Fact]
    public void ZA270_the_show_more_text_is_the_admin_s_text_with_the_counts()
    {
        var more = new TreeLoadMore { Skip = 100, TotalItems = 350 };

        Assert.Equal("[shared_treeShowMore_other:100,[shared_treeNotShown_other:250]]", MarkerText.Instance.ShowMoreText(more));
        Assert.Equal("[shared_treeShowMore_other:100,[shared_treeNotShown_other:250]]", TreeExtensions.TreeNodeText(MarkerText.Instance)(more));
        Assert.Equal(string.Empty, TreeExtensions.TreeNodeText(more));
    }

    [Fact]
    public async Task ZA270_the_trees_show_more_row_is_drawn_in_the_admin_s_language()
    {
        var more = new TreeLoadMore { Skip = 0, TotalItems = 120 };
        var templates = new[]
        {
            TreeExtensions.CreateContentTreeTemplate<object>(new object(), _ => Task.CompletedTask, MarkerText.Instance),
            TreeExtensions.CreateMediaTreeTemplate<object>(new object(), _ => Task.CompletedTask, MarkerText.Instance),
            TreeExtensions.CreateStandardTreeTemplate<object>(new object(), _ => Task.CompletedTask, MarkerText.Instance)
        };

        foreach (var template in templates)
        {
            var html = await AdminRenderer.RenderAsync<FragmentHost>(_ => { }, new Dictionary<string, object?>
            {
                [nameof(FragmentHost.Content)] = template(TreeItemOf(more))
            });

            Assert.Contains("[shared_treeShowMore_other:100,[shared_treeNotShown_other:120]]", html);
            Assert.DoesNotContain("not shown", html);
        }
    }

    // ZA-432: an unpublished page's name was drawn at 60% opacity (3.3:1 on white, under WCAG's 4.5:1).
    // The italics are zauber-tree-pending on the name span, still the last span before the name text.
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task ZA432_a_page_that_is_not_published_has_its_name_in_italics_at_full_contrast(bool published,
        bool italic)
    {
        var page = new ZauberCMS.Core.Content.Models.Content { Name = "Offers", Published = published };
        var template = TreeExtensions.CreateContentTreeTemplate<object>(new object(), _ => Task.CompletedTask,
            MarkerText.Instance);

        var html = await AdminRenderer.RenderAsync<FragmentHost>(_ => { }, new Dictionary<string, object?>
        {
            [nameof(FragmentHost.Content)] = template(TreeItemOf(page))
        });

        var name = html[..html.IndexOf("Offers", StringComparison.Ordinal)];
        name = name[name.LastIndexOf("<span", StringComparison.Ordinal)..];
        Assert.DoesNotContain("opacity", name, StringComparison.Ordinal);
        Assert.Equal(italic, name.Contains("zauber-tree-pending", StringComparison.Ordinal));
        // R2.5 (guide §7.2 states 1 and 9, ZA-702): a published page has no mark and a draft is its italic name, as the
        // approved 02b draws them; the status dots of P1 (all grey: their tone was on the dot's own span) are gone
        Assert.DoesNotContain("zauber-status-", html, StringComparison.Ordinal);
        // ZA-439: and said in words, for a screen reader
        Assert.Equal(!published, html.Contains("<span class=\"rz-sr-only\">[trees_pageUnpublished]</span>", StringComparison.Ordinal));
        // R2.5: the whole name is the row's tooltip
        Assert.Contains("title=\"Offers\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ZA703_a_restricted_page_has_a_lock_said_in_words_and_its_type_icon_keeps_its_colour()
    {
        var page = new ZauberCMS.Core.Content.Models.Content
        {
            Name = "Offers",
            Published = true,
            ContentType = new ZauberCMS.Core.Content.Models.ContentType { Icon = "description" },
            ContentRoles = [new ZauberCMS.Core.Membership.Models.ContentRole()]
        };
        var template = TreeExtensions.CreateContentTreeTemplate<object>(new object(), _ => Task.CompletedTask,
            MarkerText.Instance);

        var html = await AdminRenderer.RenderAsync<FragmentHost>(_ => { }, new Dictionary<string, object?>
        {
            [nameof(FragmentHost.Content)] = template(TreeItemOf(page))
        });

        // R2.5 (guide §7.2 state 11, 02b): a 16px lock at the row's end, said as ", protected". ZA-703: the red type
        // icon it replaces had lost its colour to the tree's icon rule (zauber-theme.css), so nothing showed it
        Assert.Contains("<span class=\"zauber-tree-state\"><i", html, StringComparison.Ordinal);
        Assert.Contains(">lock</i>", html, StringComparison.Ordinal);
        Assert.Contains("<span class=\"rz-sr-only\">[trees_protected]</span>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("zauber-tree-restricted", html, StringComparison.Ordinal);
        Assert.DoesNotContain("color: var(--rz-danger)", html, StringComparison.Ordinal);
    }

    // ZA-439 (ZA-400 in Phase 10r): the media tree asked for "image.png??width=25…", so the resizer read no width and
    // sent the image whole; the thumbnail goes through the site's image address writer (MediaThumbnail, D255)
    [Fact]
    public async Task ZA439_the_media_tree_asks_for_a_small_thumbnail()
    {
        var image = new ZauberCMS.Core.Media.Models.Media
            { Name = "harbour.png", Url = "media/1/harbour.png", MediaType = ZauberCMS.Core.Media.Models.MediaType.Image };
        var template = TreeExtensions.CreateMediaTreeTemplate<object>(new object(), _ => Task.CompletedTask,
            MarkerText.Instance);

        var html = await AdminRenderer.RenderAsync<FragmentHost>(
            services => services.AddSingleton<ZauberCMS.Core.Media.Interfaces.IImageUrlGenerator,
                ZauberCMS.Core.Media.Services.ImageResizeUrlGenerator>(),
            new Dictionary<string, object?>
            {
                [nameof(FragmentHost.Content)] = template(TreeItemOf(image))
            });

        Assert.Contains("media/1/harbour.png?width=25&amp;height=25", html, StringComparison.Ordinal);
        Assert.DoesNotContain("??", html, StringComparison.Ordinal);
    }

    [Fact]
    public void ZA270_the_english_show_more_text_is_in_the_shared_file()
    {
        var english = new ServiceCollectionLocalizer().Text;

        Assert.Equal("Show 100 more (250 not shown)",
            english.ShowMoreText(new TreeLoadMore { Skip = 100, TotalItems = 350 }));
        // Plural forms (D170): a count of one reads as English's one form, here the same words.
        Assert.Equal("Show 1 more (1 not shown)",
            english.ShowMoreText(new TreeLoadMore { Skip = 100, TotalItems = 101 }));
    }

    [Fact]
    public void The_sign_out_page_says_its_language()
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-FR");
            var controller = new AuthController(null!, null!, new FixedAntiforgery(), null!, null!,
                new ServiceCollectionLocalizer().Text)
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
            };

            var page = controller.LogoutGet().Content!;

            Assert.StartsWith("<!doctype html><html lang=\"fr-FR\">", page, StringComparison.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    private sealed class FixedAntiforgery : IAntiforgery
    {
        public AntiforgeryTokenSet GetAndStoreTokens(HttpContext httpContext) =>
            new("request-token", "cookie-token", "__RequestVerificationToken", "RequestVerificationToken");

        public AntiforgeryTokenSet GetTokens(HttpContext httpContext) => GetAndStoreTokens(httpContext);
        public Task<bool> IsRequestValidAsync(HttpContext httpContext) => Task.FromResult(true);
        public Task ValidateRequestAsync(HttpContext httpContext) => Task.CompletedTask;
        public void SetCookieTokenAndHeader(HttpContext httpContext) { }
    }

    /// <summary>A tree item as Radzen gives it to a template: the template reads only its Value.</summary>
    private static RadzenTreeItem TreeItemOf(object value)
    {
#pragma warning disable BL0005 // Radzen sets it when it renders the tree; the test gives the template the same context
        return new RadzenTreeItem { Value = value };
#pragma warning restore BL0005
    }

    /// <summary>The admin's real text (the English resources), as every component gets it.</summary>
    private sealed class ServiceCollectionLocalizer
    {
        public IStringLocalizer<ZauberText> Text { get; }

        public ServiceCollectionLocalizer()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            AdminRenderer.AddImportedServices(services);
            Text = services.BuildServiceProvider().GetRequiredService<IStringLocalizer<ZauberText>>();
        }
    }

    /// <summary>Text that shows which key was asked for, and with what.</summary>
    private sealed class MarkerText : IStringLocalizer<ZauberText>
    {
        public static readonly MarkerText Instance = new();

        public LocalizedString this[string name] => new(name, $"[{name}]");

        public LocalizedString this[string name, params object[] arguments] =>
            new(name, $"[{name}:{string.Join(",", arguments)}]");

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    /// <summary>Renders a fragment, as a tree renders its template.</summary>
    public sealed class FragmentHost : ComponentBase
    {
        [Parameter] public RenderFragment? Content { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, Content);
    }

    /// <summary>An editor that draws nothing.</summary>
    public sealed class EmptyEditor : ComponentBase
    {
        [Parameter] public string? Value { get; set; }
        [Parameter] public EventCallback<string> ValueChanged { get; set; }
        [Parameter] public string? Settings { get; set; }
        [Parameter] public ZauberCMS.Core.Content.Models.Content? Content { get; set; }
    }
}
