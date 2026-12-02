using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Radzen;
using ZauberCMS.Components.Account.Shared;
using ZauberCMS.Components.Pages;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Settings;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Services;

namespace ZauberCMS.Components.Tests.Account;

/// <summary>
/// R8.4 (J01–J04, J08): split BlankLayout, StatusMessage icons and id, and the site fallback pages.
/// </summary>
public class AccountPagesTests
{
    [Fact]
    public async Task BlankLayout_renders_split_art_brand_and_password_script()
    {
        var html = await AdminRenderer.RenderAsync<LayoutView>(
            services =>
            {
                services.AddRadzenComponents();
                services.AddSingleton(Options.Create(new ZauberSettings()));
            },
            new Dictionary<string, object?>
            {
                [nameof(LayoutView.Layout)] = typeof(BlankLayout),
                [nameof(LayoutView.ChildContent)] = (RenderFragment)(b => b.AddContent(0, "content"))
            });

        Assert.Contains("class=\"zauber-account\"", html, StringComparison.Ordinal);
        Assert.Contains("class=\"zauber-account-art\"", html, StringComparison.Ordinal);
        // Blazor's HtmlRenderer serialises empty-string alt="" as boolean-form alt; both mean empty alt in HTML5
        Assert.Matches("<img [^>]*\\balt(?:=\"\")?(?:\\s|>|/)", html);
        Assert.Contains("hat.jpg", html, StringComparison.Ordinal);
        Assert.Contains("class=\"zauber-account-brand\"", html, StringComparison.Ordinal);
        Assert.Contains("class=\"zauber-account-mark\"", html, StringComparison.Ordinal);
        Assert.Contains("Zauber", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(ResultMessageType.Error, "zauber-alert-error", "alert", "error")]
    [InlineData(ResultMessageType.Success, "zauber-alert-success", "status", "check_circle")]
    [InlineData(ResultMessageType.Warning, "zauber-alert-warning", "alert", "warning")]
    [InlineData(ResultMessageType.Info, "zauber-alert-info", "status", "info")]
    public async Task StatusMessage_renders_icon_and_id_for_each_kind(
        ResultMessageType type, string kindClass, string role, string glyph)
    {
        var html = await AdminRenderer.RenderAsync<StatusMessage>(
            services => services.AddSingleton<IHtmlSanitizerService>(new DefaultHtmlSanitizerService()),
            new Dictionary<string, object?>
            {
                [nameof(StatusMessage.Id)] = "test-alert",
                [nameof(StatusMessage.ResultMessages)] = new List<ResultMessage> { new("Message text", type) }
            });

        Assert.Contains($"id=\"test-alert\" class=\"zauber-alert {kindClass}\" role=\"{role}\"", html, StringComparison.Ordinal);
        Assert.Matches($"<i [^>]*class=\"notranslate rzi zauber-alert-icon\"[^>]*>{glyph}</i>", html);
    }

    [Fact]
    public async Task NotFound404_renders_heading_lede_and_home_link()
    {
        var html = await AdminRenderer.RenderAsync<NotFound404>(_ => { });

        Assert.Contains("<h1 class=\"zauber-page-title\">We can&#x27;t find that page</h1>", html, StringComparison.Ordinal);
        Assert.Contains("The address may be mistyped, or the page has moved or been removed.", html, StringComparison.Ordinal);
        Assert.Contains("Go to the home page", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MissingView_renders_heading_and_updated_detail()
    {
        var html = await AdminRenderer.RenderAsync<MissingView>(_ => { },
            new Dictionary<string, object?>
            {
                [nameof(MissingView.Content)] = new Content { Name = "Journal" }
            });

        Assert.Contains("<h1 class=\"zauber-page-title\">Missing view</h1>", html, StringComparison.Ordinal);
        Assert.Contains("The page &#x27;Journal&#x27; has no view: none is selected for it, or the one selected has been deleted.", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NewSite_renders_primary_admin_button_and_external_docs_link()
    {
        var html = await AdminRenderer.RenderAsync<NewSite>(services => services.AddRadzenComponents());

        Assert.Contains("<h1 class=\"zauber-page-title\">New install</h1>", html, StringComparison.Ordinal);
        Assert.Contains("There&#x27;s no content yet. Sign in to the admin with the administrator account you created when you installed the site.", html, StringComparison.Ordinal);
        Assert.DoesNotContain("zauber-account-logo", html, StringComparison.Ordinal);
        Assert.Contains("Go to the admin", html, StringComparison.Ordinal);
        Assert.Contains("Documentation and videos", html, StringComparison.Ordinal);
        Assert.Contains("open_in_new", html, StringComparison.Ordinal);
        Assert.Contains("(opens in a new tab)", html, StringComparison.Ordinal);
    }
}
