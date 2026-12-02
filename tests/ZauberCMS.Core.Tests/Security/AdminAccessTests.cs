using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Membership.Middleware;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Seo;
using ZauberCMS.Core.Seo.Interfaces;
using ZauberCMS.Core.Seo.Models;
using ZauberCMS.Core.Seo.Parameters;
using ZauberCMS.Core.Settings;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Security;

/// <summary>
/// Everything under /admin is for administrators unless a page says otherwise itself, and the admin IP allow-list
/// applies to every admin request (ZA-132, ZA-060).
/// </summary>
public class AdminAccessTests : IAsyncLifetime
{
    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync();

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Theory]
    [InlineData("/admin", true)]
    [InlineData("/Admin/Content", true)]
    [InlineData("/ADMIN/seo/redirects?x=1", true)]
    [InlineData("https://site.test/admin/users#top", true)]
    [InlineData("/administrator", false)]
    [InlineData("/blog/admin", false)]
    [InlineData("/", false)]
    [InlineData("", false)]
    public void Admin_paths_are_recognised_whatever_the_case(string path, bool expected)
    {
        Assert.Equal(expected, AdminAccess.IsAdminPath(path));
    }

    [Theory]
    [InlineData("http://localhost/site/", "http://localhost/site/admin/content", true)]
    [InlineData("http://localhost/site/", "http://localhost/site/Admin?x=1", true)]
    [InlineData("http://localhost/site/", "http://localhost/site/blog/admin", false)]
    [InlineData("http://localhost/site/", "http://localhost/site/administration", false)]
    [InlineData("http://localhost/", "http://localhost/admin/users#top", true)]
    [InlineData("http://localhost/", "http://localhost/", false)]
    public void ZA199_the_admin_is_recognised_below_the_path_base(string baseUri, string uri, bool expected)
    {
        var navigation = new FixedNavigationManager(baseUri, uri);

        Assert.Equal(expected, AdminAccess.IsAdminPath(navigation));
    }

    [Fact]
    public void ZA199_the_base_relative_path_leaves_out_the_path_base_and_the_query()
    {
        var navigation = new FixedNavigationManager("http://localhost/site/", "http://localhost/site/admin/media?x=1");

        Assert.Equal("/admin/media", AdminAccess.GetBaseRelativePath(navigation));
        // What App.razor and Routes.razor tested before: the absolute address keeps the path base
        Assert.False(AdminAccess.IsAdminPath(navigation.Uri));
    }

    [Theory]
    [InlineData("/admin/settings", "/admin/settings")]
    [InlineData("http://localhost/site/admin/users?x=1", "/site/admin/users?x=1")]
    [InlineData("http://LOCALHOST/site/", "/site/")]
    [InlineData("http://localhost/site", "/site")]
    [InlineData("https://evil.example/admin", null)]
    [InlineData("http://localhost/other/admin", null)]
    [InlineData("//evil.example/admin", null)]
    [InlineData("/\\evil.example", null)]
    [InlineData("javascript:alert(1)", null)]
    [InlineData("admin", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void ZA201_only_an_address_on_this_site_is_kept_as_the_return_address(string? returnUrl, string? expected)
    {
        var navigation = new FixedNavigationManager("http://localhost/site/", "http://localhost/site/account/login");

        Assert.Equal(expected, navigation.ToLocalReturnUrl(returnUrl));
    }

    [Theory]
    [InlineData("http://localhost//evil.example/x")]
    [InlineData(@"http://localhost/\evil.example")]
    public void ZA201_an_address_on_this_site_that_a_browser_reads_as_another_host_is_not_kept(string returnUrl)
    {
        var navigation = new FixedNavigationManager("http://localhost/", "http://localhost/account/login");

        Assert.Null(navigation.ToLocalReturnUrl(returnUrl));
    }

    [Fact]
    public async Task An_admin_page_without_its_own_authorisation_sends_an_anonymous_visitor_to_sign_in()
    {
        var (context, passedOn) = await RequestAsync("/admin/plugin-page", user: null);

        Assert.False(passedOn);
        Assert.Equal(StatusCodes.Status302Found, context.Response.StatusCode);
        Assert.Contains("/account/login", context.Response.Headers.Location.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task An_admin_page_without_its_own_authorisation_refuses_a_signed_in_non_administrator()
    {
        var (context, passedOn) = await RequestAsync("/admin/plugin-page", User("Member"));

        Assert.False(passedOn);
        Assert.NotEqual(StatusCodes.Status200OK, context.Response.StatusCode);
    }

    [Fact]
    public async Task An_administrator_gets_through()
    {
        var (_, passedOn) = await RequestAsync("/admin/plugin-page", User(Constants.Roles.AdminRoleName));

        Assert.True(passedOn);
    }

    [Fact]
    public async Task A_page_that_declares_its_own_authorisation_is_left_to_the_authorisation_middleware()
    {
        var (_, withAuthorize) = await RequestAsync("/admin/editors-only", user: null, new AuthorizeAttribute { Roles = "Editor" });
        var (_, withAllowAnonymous) = await RequestAsync("/admin/public-status", user: null, new AllowAnonymousAttribute());

        Assert.True(withAuthorize);
        Assert.True(withAllowAnonymous);
    }

    [Fact]
    public async Task Pages_outside_admin_are_not_touched()
    {
        var (_, passedOn) = await RequestAsync("/blog/post", user: null);

        Assert.True(passedOn);
    }

    [Fact]
    public async Task With_an_IP_allow_list_an_admin_request_from_another_address_gets_403_even_for_an_administrator()
    {
        using (var scope = _site.CreateScope())
        {
            var dataService = scope.ServiceProvider.GetRequiredService<IDataService>();
            Assert.True(await dataService.SaveGlobalSettings(new GlobalSettings { AllowedAdminIpAddress = ["203.0.113.5"] }));
        }

        var admin = User(Constants.Roles.AdminRoleName);
        var (refused, refusedPassedOn) = await RequestAsync("/admin/content", admin, remoteIp: "198.51.100.7");
        var (_, allowedPassedOn) = await RequestAsync("/admin/content", admin, remoteIp: "203.0.113.5");
        var (_, publicPassedOn) = await RequestAsync("/blog/post", user: null, remoteIp: "198.51.100.7");

        Assert.False(refusedPassedOn);
        Assert.Equal(StatusCodes.Status403Forbidden, refused.Response.StatusCode);
        Assert.Equal("no-store", refused.Response.Headers.CacheControl.ToString());
        Assert.True(allowedPassedOn);
        Assert.True(publicPassedOn);
    }

    [Fact]
    public async Task R86_IP_refusal_reexecutes_static_account_page_for_GET_and_restores_request_path()
    {
        using (var scope = _site.CreateScope())
        {
            var dataService = scope.ServiceProvider.GetRequiredService<IDataService>();
            Assert.True(await dataService.SaveGlobalSettings(new GlobalSettings { AllowedAdminIpAddress = ["203.0.113.5"] }));
        }

        using var reqScope = _site.CreateScope();
        var invokedPath = (string?)null;
        var invoked = 0;
        var refusedEndpoint = new RouteEndpoint(
            ctx =>
            {
                invoked++;
                invokedPath = ctx.Request.Path.Value;
                return ctx.Response.WriteAsync("Refused page body");
            },
            RoutePatternFactory.Parse("/Account/AdminAddressRefused"),
            order: 0,
            new EndpointMetadataCollection(),
            "AdminAddressRefused");

        var services = new ServiceCollection();
        services.AddSingleton<EndpointDataSource>(new DefaultEndpointDataSource(refusedEndpoint));
        await using var sp = services.BuildServiceProvider();

        var passedOn = false;
        var middleware = new AdminAccessMiddleware(_ =>
        {
            passedOn = true;
            return Task.CompletedTask;
        }, NullLogger<AdminAccessMiddleware>.Instance);

        var context = new DefaultHttpContext { RequestServices = sp };
        context.Request.Method = HttpMethods.Get;
        context.Request.Path = "/admin/content";
        context.Response.Body = new MemoryStream();
        context.Connection.RemoteIpAddress = IPAddress.Parse("198.51.100.7");
        context.User = User(Constants.Roles.AdminRoleName);

        await middleware.InvokeAsync(context, reqScope.ServiceProvider.GetRequiredService<IDataService>(),
            reqScope.ServiceProvider.GetRequiredService<IBackOfficeAccessService>());

        Assert.False(passedOn);
        Assert.Equal(1, invoked);
        Assert.Equal("/account/adminaddressrefused", invokedPath, ignoreCase: true);
        Assert.Equal("/admin/content", context.Request.Path.Value);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());

        // POST is refused with bare 403 without invoking the static GET page
        var postContext = new DefaultHttpContext { RequestServices = sp };
        postContext.Request.Method = HttpMethods.Post;
        postContext.Request.Path = "/admin/content";
        postContext.Response.Body = new MemoryStream();
        postContext.Connection.RemoteIpAddress = IPAddress.Parse("198.51.100.7");
        await middleware.InvokeAsync(postContext, reqScope.ServiceProvider.GetRequiredService<IDataService>(),
            reqScope.ServiceProvider.GetRequiredService<IBackOfficeAccessService>());

        Assert.Equal(1, invoked);
        Assert.Equal(StatusCodes.Status403Forbidden, postContext.Response.StatusCode);
    }

    [Fact]
    public async Task R86_Refused_admin_GET_redirects_users_with_a_section_to_admin_no_access_and_others_to_AccessDenied()
    {
        using var scope = _site.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(Microsoft.AspNetCore.Identity.IdentityConstants.ApplicationScheme);

        // Editor (seeded with Content + Media sections) refused Settings -> /admin/noaccess?path=%2Fadmin%2Fsettings
        var editorContext = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        editorContext.Request.Method = HttpMethods.Get;
        editorContext.Request.Path = "/admin/settings";
        editorContext.User = User("Editor");
        await options.Events.OnRedirectToAccessDenied(new RedirectContext<CookieAuthenticationOptions>(
            editorContext, new AuthenticationScheme("Identity.Application", null, typeof(CookieAuthenticationHandler)),
            options, new AuthenticationProperties(), "/Account/AccessDenied?ReturnUrl=%2Fadmin%2Fsettings"));
        Assert.Equal("/admin/noaccess?path=%2Fadmin%2Fsettings", editorContext.Response.Headers.Location.ToString());

        // Member (0 sections) refused Settings -> /Account/AccessDenied
        var memberContext = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        memberContext.Request.Method = HttpMethods.Get;
        memberContext.Request.Path = "/admin/settings";
        memberContext.User = User("Member");
        await options.Events.OnRedirectToAccessDenied(new RedirectContext<CookieAuthenticationOptions>(
            memberContext, new AuthenticationScheme("Identity.Application", null, typeof(CookieAuthenticationHandler)),
            options, new AuthenticationProperties(), "/Account/AccessDenied?ReturnUrl=%2Fadmin%2Fsettings"));
        Assert.Equal("/Account/AccessDenied?ReturnUrl=%2Fadmin%2Fsettings", memberContext.Response.Headers.Location.ToString());
    }

    [Theory]
    [InlineData("203.0.113.5", "203.0.113.5", true)]
    [InlineData("::ffff:203.0.113.5", "203.0.113.5", true)]
    [InlineData("203.0.113.6", "203.0.113.5", false)]
    [InlineData("203.0.113.5", " 203.0.113.5 ", true)]
    [InlineData("203.0.113.5", "not-an-address", false)]
    public void The_allow_list_compares_addresses_not_text(string remote, string allowed, bool expected)
    {
        Assert.Equal(expected, AdminAccess.IsAllowedAddress(IPAddress.Parse(remote), [allowed]));
    }

    [Fact]
    public void An_unknown_remote_address_is_refused_when_a_list_is_set_and_allowed_when_it_is_empty()
    {
        Assert.False(AdminAccess.IsAllowedAddress(null, ["203.0.113.5"]));
        Assert.True(AdminAccess.IsAllowedAddress(null, []));
        Assert.True(AdminAccess.IsAllowedAddress(IPAddress.Parse("198.51.100.7"), ["", " "]));
    }

    [Fact]
    public void Forwarded_headers_trust_only_the_configured_proxies()
    {
        var options = ZauberSetup.BuildForwardedHeadersOptions(new ForwardedHeadersSettings
        {
            Enabled = true, KnownProxies = ["10.0.0.4"], KnownNetworks = ["10.1.0.0/16"]
        });

        Assert.Equal(ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto, options.ForwardedHeaders);
        Assert.Contains(IPAddress.Parse("10.0.0.4"), options.KnownProxies);
        Assert.Contains(options.KnownIPNetworks, n => n.Contains(IPAddress.Parse("10.1.2.3")));
        Assert.DoesNotContain(options.KnownIPNetworks, n => n.Contains(IPAddress.Parse("198.51.100.7")));
    }

    [Theory]
    [InlineData("proxy.internal", null)]
    [InlineData(null, "10.0.0.0")]
    public void A_proxy_setting_that_is_not_an_address_stops_startup(string? proxy, string? network)
    {
        Assert.Throws<InvalidOperationException>(() => ZauberSetup.BuildForwardedHeadersOptions(
            new ForwardedHeadersSettings
            {
                Enabled = true,
                KnownProxies = proxy == null ? null : [proxy],
                KnownNetworks = network == null ? null : [network]
            }));
    }

    [Theory]
    [InlineData("/new-page", true)]
    [InlineData("/", true)]
    [InlineData("https://partner.example/landing", true)]
    [InlineData("http://partner.example", true)]
    [InlineData("//evil.example", false)]
    [InlineData("/\\evil.example", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("data:text/html,<script>alert(1)</script>", false)]
    [InlineData("new-page", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void A_redirect_may_go_to_a_local_path_or_an_http_address_only(string? toUrl, bool expected)
    {
        Assert.Equal(expected, RedirectTarget.IsValid(toUrl));
    }

    [Fact]
    public async Task Saving_a_redirect_to_a_script_address_is_refused()
    {
        using var scope = _site.CreateScope();
        var seoService = scope.ServiceProvider.GetRequiredService<ISeoService>();

        var refused = await seoService.SaveRedirectAsync(new SaveRedirectParameters
        {
            Redirect = new SeoRedirect { FromUrl = "/old", ToUrl = "javascript:alert(1)" }
        }, TestContext.Current.CancellationToken);
        var saved = await seoService.SaveRedirectAsync(new SaveRedirectParameters
        {
            Redirect = new SeoRedirect { FromUrl = "/old", ToUrl = "/new" }
        }, TestContext.Current.CancellationToken);

        Assert.False(refused.Success);
        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
    }

    [Fact]
    public async Task ZA096_An_admin_response_refuses_enhanced_navigation_so_the_browser_loads_a_full_page()
    {
        var (adminHeader, adminPassedOn) = await EnhancedNavigationHeaderAsync("/admin/content");
        var (siteHeader, _) = await EnhancedNavigationHeaderAsync("/blog/post");

        // blazor.web.js retries an enhanced navigation as a full page load when "allow" is missing
        Assert.True(adminPassedOn);
        Assert.Null(adminHeader);
        Assert.Equal("allow", siteHeader);
    }

    [Fact]
    public async Task ZA1480_An_account_response_refuses_enhanced_navigation_so_account_scripts_run()
    {
        var (loginHeader, loginPassedOn) = await EnhancedNavigationHeaderAsync("/Account/Login");
        var (registerHeader, registerPassedOn) = await EnhancedNavigationHeaderAsync("/account/register");

        Assert.True(loginPassedOn);
        Assert.True(registerPassedOn);
        Assert.Null(loginHeader);
        Assert.Null(registerHeader);
    }

    /// <summary>The <c>blazor-enhanced-nav</c> response header once the response starts, after an endpoint that
    /// accepted the enhanced navigation (as Blazor's does).</summary>
    private async Task<(string? Header, bool PassedOn)> EnhancedNavigationHeaderAsync(string path)
    {
        using var scope = _site.CreateScope();
        var passedOn = false;
        var middleware = new AdminAccessMiddleware(context =>
        {
            passedOn = true;
            context.Response.Headers[AdminAccess.EnhancedNavigationHeader] = "allow";
            return Task.CompletedTask;
        }, NullLogger<AdminAccessMiddleware>.Instance);

        var response = new StartableResponseFeature();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Features.Set<Microsoft.AspNetCore.Http.Features.IHttpResponseFeature>(response);
        context.Request.Path = path;
        context.User = User(Constants.Roles.AdminRoleName);
        context.SetEndpoint(new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(), "test page"));

        await middleware.InvokeAsync(context, scope.ServiceProvider.GetRequiredService<IDataService>(),
            scope.ServiceProvider.GetRequiredService<IBackOfficeAccessService>());
        await response.StartAsync();
        string? header = context.Response.Headers[AdminAccess.EnhancedNavigationHeader];
        return (header, passedOn);
    }

    /// <summary>A response feature that runs its <c>OnStarting</c> callbacks when told to, as a server does when the
    /// response starts (the default feature drops them).</summary>
    private sealed class StartableResponseFeature : Microsoft.AspNetCore.Http.Features.HttpResponseFeature
    {
        private readonly List<(Func<object, Task> Callback, object State)> _starting = [];

        public override void OnStarting(Func<object, Task> callback, object state) => _starting.Add((callback, state));

        public async Task StartAsync()
        {
            // Last registered first, as Kestrel does
            for (var i = _starting.Count - 1; i >= 0; i--)
            {
                await _starting[i].Callback(_starting[i].State);
            }
        }
    }

    /// <summary>A navigation manager at a fixed address, as a request or a circuit gives one.</summary>
    private sealed class FixedNavigationManager : Microsoft.AspNetCore.Components.NavigationManager
    {
        public FixedNavigationManager(string baseUri, string uri) => Initialize(baseUri, uri);
    }

    private static ClaimsPrincipal User(string role) => new(new ClaimsIdentity(
        [new Claim(ClaimTypes.Name, "someone"), new Claim(ClaimTypes.Role, role)], "Test"));

    private async Task<(HttpContext Context, bool PassedOn)> RequestAsync(string path, ClaimsPrincipal? user,
        object? endpointMetadata = null, string? remoteIp = null)
    {
        using var scope = _site.CreateScope();
        var passedOn = false;
        var middleware = new AdminAccessMiddleware(_ =>
        {
            passedOn = true;
            return Task.CompletedTask;
        }, NullLogger<AdminAccessMiddleware>.Instance);

        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Request.Path = path;
        context.Response.Body = new MemoryStream();
        context.Connection.RemoteIpAddress = remoteIp == null ? null : IPAddress.Parse(remoteIp);
        if (user != null)
        {
            context.User = user;
        }

        var metadata = endpointMetadata == null ? new EndpointMetadataCollection() : new EndpointMetadataCollection(endpointMetadata);
        context.SetEndpoint(new Endpoint(_ => Task.CompletedTask, metadata, "test page"));

        await middleware.InvokeAsync(context, scope.ServiceProvider.GetRequiredService<IDataService>(),
            scope.ServiceProvider.GetRequiredService<IBackOfficeAccessService>());
        return (context, passedOn);
    }
}
