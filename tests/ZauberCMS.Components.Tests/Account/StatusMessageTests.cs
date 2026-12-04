using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Account.Shared;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Membership;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Services;

namespace ZauberCMS.Components.Tests.Account;

/// <summary>
/// ZA-280: an account page's status message was an error only when its text started with the English word "Error",
/// so a translated error showed as a success. The type now travels with the message.
/// </summary>
public class StatusMessageTests
{
    [Fact]
    public void A_status_with_a_type_writes_the_type_beside_the_message()
    {
        var context = new DefaultHttpContext();
        var navigation = new TestNavigationManager();
        var manager = new IdentityRedirectManager(navigation);

        // .NET 10/11 BlazorDisableThrowNavigationException=true: NavigateTo returns normally without throwing
        manager.RedirectToWithStatus("Account/Login", "Erreur du fournisseur", ResultMessageType.Error, context);

        Assert.Equal("Account/Login", navigation.NavigatedTo);
        var cookies = context.Response.Headers.SetCookie.ToString();
        Assert.Contains($"{IdentityRedirectManager.StatusTypeCookieName}=Error", cookies, StringComparison.Ordinal);
        Assert.Contains($"{IdentityRedirectManager.StatusCookieName}=", cookies, StringComparison.Ordinal);
    }

    [Fact]
    public void IdentityRedirectManager_does_not_throw_or_declare_DoesNotReturn_for_net11_static_ssr()
    {
        // With BlazorDisableThrowNavigationException=true in .NET 10/11, NavigationManager.NavigateTo sets the static
        // SSR redirect and returns normally. IdentityRedirectManager must not throw InvalidOperationException after it
        // and must not carry [DoesNotReturn] so callers explicitly return after redirecting.
        foreach (var method in typeof(IdentityRedirectManager).GetMethods().Where(m => m.Name.StartsWith("RedirectTo", StringComparison.Ordinal)))
        {
            Assert.False(method.IsDefined(typeof(System.Diagnostics.CodeAnalysis.DoesNotReturnAttribute), inherit: true),
                $"{method.Name} must not carry [DoesNotReturn].");
        }

        var navigation = new RecordingNavigationManager("https://localhost/", "https://localhost/Account/Login?returnUrl=%2Fadmin");
        var manager = new IdentityRedirectManager(navigation);
        var context = new DefaultHttpContext();

        manager.RedirectTo("/admin");
        Assert.Equal("https://localhost/admin", navigation.NavigatedTo);

        manager.RedirectTo("Account/Login", new Dictionary<string, object?> { ["returnUrl"] = "/admin" });
        Assert.Equal("https://localhost/Account/Login?returnUrl=%2Fadmin", navigation.NavigatedTo);

        manager.RedirectToCurrentPage();
        Assert.Equal("https://localhost/Account/Login", navigation.NavigatedTo);

        manager.RedirectToWithStatus("Account/Login", "Done", context);
        Assert.Equal("https://localhost/Account/Login", navigation.NavigatedTo);

        manager.RedirectToWithStatus("Account/Login", "Failed", ResultMessageType.Error, context);
        Assert.Equal("https://localhost/Account/Login", navigation.NavigatedTo);

        manager.RedirectToCurrentPageWithStatus("Saved", context);
        Assert.Equal("https://localhost/Account/Login", navigation.NavigatedTo);

        manager.RedirectToCurrentPageWithStatus("Error", ResultMessageType.Error, context);
        Assert.Equal("https://localhost/Account/Login", navigation.NavigatedTo);
    }

    [Fact]
    public void ZP031_the_current_page_variant_carries_the_type_and_keeps_the_path_base()
    {
        // ZP-031 (D173): RedirectToCurrentPageWithStatus had no type, so a site's page that used it fell back to the
        // "starts with Error" rule, which a translation breaks
        var context = new DefaultHttpContext();
        context.Request.PathBase = "/site";
        var navigation = new RecordingNavigationManager("https://localhost/site/", "https://localhost/site/Account/Manage?tab=email");
        var manager = new IdentityRedirectManager(navigation);

        manager.RedirectToCurrentPageWithStatus("Impossible d'enregistrer", ResultMessageType.Error, context);

        // The current page without its query, below the path base (D101)
        Assert.Equal("https://localhost/site/Account/Manage", navigation.NavigatedTo);
        var cookies = context.Response.Headers.SetCookie.ToArray();
        Assert.Contains(cookies, c => c!.StartsWith($"{IdentityRedirectManager.StatusTypeCookieName}=Error", StringComparison.Ordinal));
        Assert.Contains(cookies, c => c!.StartsWith($"{IdentityRedirectManager.StatusCookieName}=", StringComparison.Ordinal));
        Assert.All(cookies, c => Assert.Contains("path=/site", c, StringComparison.OrdinalIgnoreCase));

        // The untyped one stays (the template's rule): no type cookie
        var untyped = new DefaultHttpContext();
        manager.RedirectToCurrentPageWithStatus("Saved", untyped);
        Assert.DoesNotContain(IdentityRedirectManager.StatusTypeCookieName, untyped.Response.Headers.SetCookie.ToString(),
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Erreur%20du%20fournisseur", "Error", "zauber-alert-error")] // a translation: the type decides
    [InlineData("Unable%20to%20login", "Error", "zauber-alert-error")]
    [InlineData("Error%20loading", null, "zauber-alert-error")] // written without a type: the template's rule
    [InlineData("Saved", null, "zauber-alert-success")]
    [InlineData("Saved", "Warning", "zauber-alert-warning")]
    public async Task The_message_from_the_cookie_is_shown_as_its_type(string message, string? type, string expected)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.Cookie = $"{IdentityRedirectManager.StatusCookieName}={message}" +
                                         (type is null ? string.Empty : $"; {IdentityRedirectManager.StatusTypeCookieName}={type}");

        var html = await RenderAsync(context, new Dictionary<string, object>());

        Assert.Contains(expected, html, StringComparison.Ordinal);
        Assert.Contains(Uri.UnescapeDataString(message), html, StringComparison.Ordinal);
        // Both are read once
        var cleared = context.Response.Headers.SetCookie.ToString();
        Assert.Contains(IdentityRedirectManager.StatusCookieName + "=", cleared, StringComparison.Ordinal);
        if (type != null)
        {
            Assert.Contains(IdentityRedirectManager.StatusTypeCookieName + "=", cleared, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task A_message_given_with_a_type_is_shown_as_that_type()
    {
        var html = await RenderAsync(new DefaultHttpContext(), new Dictionary<string, object>
        {
            [nameof(StatusMessage.Message)] = "Nous n'avons pas pu vous connecter",
            [nameof(StatusMessage.MessageType)] = ResultMessageType.Error
        });

        Assert.Contains("zauber-alert-error", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_message_from_the_cookie_is_text_and_its_kind_is_hidden_without_radzen_s_theme()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.Cookie = $"{IdentityRedirectManager.StatusCookieName}={Uri.EscapeDataString("<b>Bold</b> & co")}; " +
                                         $"{IdentityRedirectManager.StatusTypeCookieName}=Error";

        var html = await RenderAsync(context, new Dictionary<string, object>());

        // Encoded once: shown as the text it is, never as markup
        Assert.Contains("&lt;b&gt;Bold&lt;/b&gt; &amp; co", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<b>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("&amp;lt;", html, StringComparison.Ordinal);
        // "Error:" for screen readers, hidden by its own style: a site's own account layout may not load Radzen's theme
        Assert.Contains("<span style=\"position: absolute; width: 1px; height: 1px;", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("standard-dark", "standard-dark")]
    [InlineData("material-dark", "standard-dark")]
    [InlineData("material", "standard")]
    [InlineData(null, "standard")]
    [InlineData("software-dark", "standard")]
    [InlineData("../../evil", "standard")]
    public void The_account_layout_is_in_the_admin_s_theme_dark_only_when_the_admin_was_left_dark(string? cookie, string expected) =>
        Assert.Equal(expected, ZauberCMS.Components.Pages.BlankLayout.ThemeNameFor(cookie));

    private static Task<string> RenderAsync(HttpContext context, Dictionary<string, object> parameters) =>
        AdminRenderer.RenderAsync<WithHttpContext>(
            services => services.AddSingleton<IHtmlSanitizerService>(new DefaultHtmlSanitizerService()),
            new Dictionary<string, object?> { [nameof(WithHttpContext.Context)] = context, [nameof(WithHttpContext.Parameters)] = parameters });

    // The account pages give StatusMessage the request as a cascading value
    private sealed class WithHttpContext : ComponentBase
    {
        [Parameter] public HttpContext Context { get; set; } = null!;
        [Parameter] public Dictionary<string, object> Parameters { get; set; } = [];

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<CascadingValue<HttpContext>>(0);
            builder.AddComponentParameter(1, nameof(CascadingValue<HttpContext>.Value), Context);
            builder.AddComponentParameter(2, nameof(CascadingValue<HttpContext>.ChildContent), (RenderFragment)(inner =>
            {
                inner.OpenComponent<StatusMessage>(0);
                inner.AddMultipleAttributes(1, Parameters);
                inner.CloseComponent();
            }));
            builder.CloseComponent();
        }
    }

    private sealed class TestNavigationManager : NavigationManager
    {
        public TestNavigationManager() => Initialize("https://localhost/", "https://localhost/Account/ExternalLogin");

        public string? NavigatedTo { get; private set; }

        protected override void NavigateToCore(string uri, NavigationOptions options) =>
            NavigatedTo = uri;
    }

    private sealed class RecordingNavigationManager : NavigationManager
    {
        public RecordingNavigationManager(string baseUri, string uri) => Initialize(baseUri, uri);

        public string? NavigatedTo { get; private set; }

        protected override void NavigateToCore(string uri, NavigationOptions options) =>
            NavigatedTo = ToAbsoluteUri(uri).ToString();
    }
}
