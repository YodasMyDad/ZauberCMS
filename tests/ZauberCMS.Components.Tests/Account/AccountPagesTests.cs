using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Radzen;
using ZauberCMS.Components.Account.Pages;
using ZauberCMS.Components.Account.Shared;
using ZauberCMS.Components.Pages;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Membership;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Plugins;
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

    // ZA-1484: ExternalLoginPicker renders nothing with 0 providers, and renders aria-hidden "or" plus
    // sentence-only buttons without icons when external providers are configured (s11-b, j03-a).
    [Fact]
    public async Task ExternalLoginPicker_renders_or_and_sentence_buttons_only_when_providers_exist()
    {
        var emptyHtml = await AdminRenderer.RenderAsync<ExternalLoginPicker>(services =>
        {
            RegisterExternalSignInServices(services, schemes: []);
        });
        Assert.True(string.IsNullOrWhiteSpace(emptyHtml), $"Expected empty output with 0 providers, got: {emptyHtml}");

        AuthenticationScheme[] schemes =
        [
            new("GitHub", "GitHub", typeof(NoOpAuthHandler)),
            new("Microsoft", null, typeof(NoOpAuthHandler))
        ];
        var html = await AdminRenderer.RenderAsync<ExternalLoginPicker>(services =>
        {
            RegisterExternalSignInServices(services, schemes: schemes);
        });

        Assert.Contains("<div class=\"zauber-account-or\" aria-hidden=\"true\">or</div>", html, StringComparison.Ordinal);
        Assert.Contains("class=\"zauber-account-providers\"", html, StringComparison.Ordinal);
        Assert.Contains("Log in using your GitHub account", html, StringComparison.Ordinal);
        Assert.Contains("Log in using your Microsoft account", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<i ", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<svg", html, StringComparison.Ordinal);
    }

    // ZA-1484: ExternalLogin (j03-f) shows "Log in with {provider}" as its h1, error StatusMessage, and Back to log in.
    [Fact]
    public async Task ExternalLogin_renders_provider_heading_error_and_back_link()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Method = "GET";
        var externalInfo = new ExternalLoginInfo(
            new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Email, "ada@example.test")], "GitHub")),
            "GitHub", "provider-key-1", "GitHub");

        var html = await AdminRenderer.RenderAsync<CascadingValue<HttpContext>>(
            services =>
            {
                services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
                services.AddSingleton(Fake<IWebHostEnvironment>.Create((method, _) =>
                    method.ReturnType == typeof(IFileProvider) ? new NullFileProvider()
                    : method.Name == "get_EnvironmentName" ? "Development"
                    : string.Empty));
                services.AddRazorComponents();
                services.AddRadzenComponents();
                services.AddSingleton<NavigationManager>(new FixedNavigationManager("https://localhost/",
                    "https://localhost/Account/ExternalLogin?Action=LoginCallback"));
                services.AddSingleton(Options.Create(new ZauberSettings()));
                services.AddSingleton<ExtensionManager>();
                services.AddSingleton<IHtmlSanitizerService>(new DefaultHtmlSanitizerService());
                services.AddSingleton<AuthenticationStateProvider>(new AnonymousAuthStateProvider());
                services.AddSingleton(Fake<IDataService>.Create((method, _) =>
                    method.Name == nameof(IDataService.GetGlobalDataAsync)
                        ? Task.FromResult<ZauberCMS.Core.Data.Models.GlobalData?>(new ZauberCMS.Core.Data.Models.GlobalData
                        {
                            Alias = ZauberCMS.Core.Constants.GlobalSettings,
                            Data = "{\"AllowRegistration\":true}"
                        })
                        : throw new NotSupportedException(method.Name)));
                RegisterExternalSignInServices(services, schemes: [], externalInfo: externalInfo,
                    externalSignInResult: SignInResult.Failed);
            },
            new Dictionary<string, object?>
            {
                [nameof(CascadingValue<HttpContext>.Value)] = httpContext,
                [nameof(CascadingValue<HttpContext>.ChildContent)] = (RenderFragment)(b =>
                {
                    b.OpenComponent<ExternalLogin>(0);
                    b.CloseComponent();
                })
            });

        Assert.Contains("<h1 class=\"zauber-page-title\">Log in with GitHub</h1>", html, StringComparison.Ordinal);
        Assert.Contains("zauber-alert-error", html, StringComparison.Ordinal);
        Assert.Contains("Back to log in", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("https://localhost/Account/ExternalLogin?RemoteError=access_denied", "access_denied")]
    [InlineData("https://localhost/Account/ExternalLogin?Action=LoginCallback", "loading")]
    public async Task ExternalLogin_redirects_and_returns_cleanly_when_NavigateTo_does_not_throw(string requestUri, string expectedCookieFragment)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Method = "GET";
        var navigation = new FixedNavigationManager("https://localhost/", requestUri);
        var remoteError = requestUri.Contains("RemoteError=", StringComparison.Ordinal);

        // When NavigateTo does not throw (BlazorDisableThrowNavigationException=true), ExternalLogin must return
        // early instead of falling through to GetExternalLoginInfoAsync or dereferencing null _externalLoginInfo.
        var _ = await AdminRenderer.RenderAsync<CascadingValue<HttpContext>>(
            services =>
            {
                services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
                services.AddSingleton(Fake<IWebHostEnvironment>.Create((method, _) =>
                    method.ReturnType == typeof(IFileProvider) ? new NullFileProvider()
                    : method.Name == "get_EnvironmentName" ? "Development"
                    : string.Empty));
                services.AddRazorComponents();
                services.AddRadzenComponents();
                services.AddSingleton<NavigationManager>(navigation);
                services.AddSingleton(Options.Create(new ZauberSettings()));
                services.AddSingleton<ExtensionManager>();
                services.AddSingleton<IHtmlSanitizerService>(new DefaultHtmlSanitizerService());
                services.AddSingleton<AuthenticationStateProvider>(new AnonymousAuthStateProvider());
                services.AddSingleton(Fake<IDataService>.Create((method, _) =>
                    throw new InvalidOperationException($"DataService.{method.Name} should not be called after redirecting.")));
                RegisterExternalSignInServices(services, schemes: [], externalInfo: null,
                    externalSignInResult: SignInResult.Failed, throwOnGetExternalLoginInfo: remoteError);
            },
            new Dictionary<string, object?>
            {
                [nameof(CascadingValue<HttpContext>.Value)] = httpContext,
                [nameof(CascadingValue<HttpContext>.ChildContent)] = (RenderFragment)(b =>
                {
                    b.OpenComponent<ExternalLogin>(0);
                    b.CloseComponent();
                })
            });

        Assert.Equal("Account/Login", navigation.NavigatedTo);
        var cookies = Uri.UnescapeDataString(httpContext.Response.Headers.SetCookie.ToString());
        Assert.Contains($"{IdentityRedirectManager.StatusTypeCookieName}=Error", cookies, StringComparison.Ordinal);
        Assert.Contains(expectedCookieFragment, cookies, StringComparison.OrdinalIgnoreCase);
    }

    private static void RegisterExternalSignInServices(
        IServiceCollection services,
        AuthenticationScheme[] schemes,
        ExternalLoginInfo? externalInfo = null,
        SignInResult? externalSignInResult = null,
        bool throwOnGetExternalLoginInfo = false)
    {
        services.AddSingleton<AntiforgeryStateProvider>(new StubAntiforgeryStateProvider());
        services.AddScoped<IdentityRedirectManager>();
        var userStore = Fake<IUserStore<User>>.Create((_, _) => throw new NotSupportedException());
        var userManager = new UserManager<User>(
            userStore,
            Options.Create(new IdentityOptions()),
            new PasswordHasher<User>(),
            [], [], new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            new ServiceCollection().BuildServiceProvider(),
            NullLogger<UserManager<User>>.Instance);
        services.AddSingleton(userManager);
        services.AddSingleton<SignInManager<User>>(new FakeSignInManager(userManager, schemes, externalInfo,
            externalSignInResult ?? SignInResult.Failed, throwOnGetExternalLoginInfo));
    }

    private sealed class FixedNavigationManager : NavigationManager
    {
        public FixedNavigationManager(string baseUri, string uri) => Initialize(baseUri, uri);

        public string? NavigatedTo { get; private set; }

        protected override void NavigateToCore(string uri, NavigationOptions options) =>
            NavigatedTo = uri;
    }

    private sealed class StubAntiforgeryStateProvider : AntiforgeryStateProvider
    {
        public override AntiforgeryRequestToken? GetAntiforgeryToken() =>
            new("test-token", "__RequestVerificationToken");
    }

    private sealed class AnonymousAuthStateProvider : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));
    }

    private sealed class NoOpAuthHandler : IAuthenticationHandler
    {
        public Task InitializeAsync(AuthenticationScheme scheme, HttpContext context) => Task.CompletedTask;
        public Task<AuthenticateResult> AuthenticateAsync() => Task.FromResult(AuthenticateResult.NoResult());
        public Task ChallengeAsync(AuthenticationProperties? properties) => Task.CompletedTask;
        public Task ForbidAsync(AuthenticationProperties? properties) => Task.CompletedTask;
    }

    private sealed class FakeSignInManager(
        UserManager<User> userManager,
        AuthenticationScheme[] schemes,
        ExternalLoginInfo? externalInfo,
        SignInResult externalSignInResult,
        bool throwOnGetExternalLoginInfo = false)
        : SignInManager<User>(
            userManager,
            new HttpContextAccessor { HttpContext = new DefaultHttpContext() },
            Fake<IUserClaimsPrincipalFactory<User>>.Create((_, _) => throw new NotSupportedException()),
            Microsoft.Extensions.Options.Options.Create(new IdentityOptions()),
            NullLogger<SignInManager<User>>.Instance,
            Fake<IAuthenticationSchemeProvider>.Create((_, _) => throw new NotSupportedException()),
            Fake<IUserConfirmation<User>>.Create((_, _) => throw new NotSupportedException()))
    {
        public override Task<IEnumerable<AuthenticationScheme>> GetExternalAuthenticationSchemesAsync() =>
            Task.FromResult<IEnumerable<AuthenticationScheme>>(schemes);

        public override Task<ExternalLoginInfo?> GetExternalLoginInfoAsync(string? expectedXsrf = null) =>
            throwOnGetExternalLoginInfo
                ? throw new InvalidOperationException("GetExternalLoginInfoAsync should not run after RemoteError redirect.")
                : Task.FromResult(externalInfo);

        public override Task<SignInResult> ExternalLoginSignInAsync(string loginProvider, string providerKey,
            bool isPersistent, bool bypassTwoFactor) =>
            Task.FromResult(externalSignInResult);
    }
}
