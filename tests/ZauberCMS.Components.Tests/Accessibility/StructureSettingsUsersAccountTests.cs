using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Radzen;
using ZauberCMS.Components.Account.Pages;
using ZauberCMS.Components.Account.Shared;
using ZauberCMS.Components.Pages;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Data.Models;
using ZauberCMS.Core.Membership;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Providers;
using ZauberCMS.Core.Security.Interfaces;
using ZauberCMS.Core.Settings;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Services;
using GlobalSettingsPage = ZauberCMS.Components.Admin.SettingsSection.GlobalSettings;

namespace ZauberCMS.Components.Tests.Accessibility;

/// <summary>
/// The Settings screens and the account pages say what their controls are (Roadmap D150–D152), and with
/// registration off the registration address shows the site's not-found view in that view's own layout (ZA-194).
/// </summary>
public class StructureSettingsUsersAccountTests
{
    [Fact]
    public async Task A_message_that_it_worked_is_a_status_and_one_that_it_did_not_is_an_alert()
    {
        var html = await AdminRenderer.RenderAsync<StatusMessage>(
            services => services.AddSingleton<IHtmlSanitizerService>(new DefaultHtmlSanitizerService()),
            new Dictionary<string, object?>
            {
                [nameof(StatusMessage.ResultMessages)] = new List<ResultMessage>
                {
                    new("Saved", ResultMessageType.Success),
                    new("Failed", ResultMessageType.Error),
                    new("Careful", ResultMessageType.Warning),
                    new("Note", ResultMessageType.Info)
                }
            });

        Assert.Contains("class=\"zauber-alert zauber-alert-success\" role=\"status\"", html, StringComparison.Ordinal);
        Assert.Contains("class=\"zauber-alert zauber-alert-error\" role=\"alert\"", html, StringComparison.Ordinal);
        Assert.Contains("class=\"zauber-alert zauber-alert-warning\" role=\"alert\"", html, StringComparison.Ordinal);
        Assert.Contains("class=\"zauber-alert zauber-alert-info\" role=\"status\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_blank_layout_s_error_message_is_closed_with_a_named_button()
    {
        var html = await AdminRenderer.RenderAsync<LayoutView>(
            services =>
            {
                services.AddRadzenComponents();
                services.AddSingleton(Microsoft.Extensions.Options.Options.Create(new ZauberSettings()));
            },
            new Dictionary<string, object?>
            {
                [nameof(LayoutView.Layout)] = typeof(BlankLayout),
                [nameof(LayoutView.ChildContent)] = (RenderFragment)(page => page.AddContent(0, "page"))
            });

        // Blazor's script closes the message from the "dismiss" class; a button is reached with the keyboard
        var dismiss = Regex.Match(html, "<button type=\"button\" class=\"dismiss\"[^>]*>");
        Assert.True(dismiss.Success, "The error message's close control is not a button");
        Assert.Contains("aria-label=\"Close\"", dismiss.Value, StringComparison.Ordinal);
        Assert.DoesNotContain("<span class=\"dismiss\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public void ZA516_every_account_page_is_shown_in_the_site_s_account_layout()
    {
        // ExternalLogin had none: its message was shown on a page with no styles at all
        var pages = Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Account", "Pages");
        var outside = Directory.EnumerateFiles(pages, "*.razor")
            .Where(file => !File.ReadAllText(file).Contains("<LayoutView Layout=", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.True(outside.Count == 0, "Not in the account layout: " + string.Join(", ", outside));
    }

    [Fact]
    public void ZA515_a_form_s_validation_summary_is_a_list_inside_an_alert_not_a_list_turned_into_one()
    {
        // role="alert" on ValidationSummary went to its <ul>: the list lost its role and its items were in no list
        var account = Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Account");
        var summaries = Directory.EnumerateFiles(account, "*.razor", SearchOption.AllDirectories)
            .SelectMany(file => Regex.Matches(File.ReadAllText(file), "<ValidationSummary[^>]*>").Select(m => (File: Path.GetFileName(file), Tag: m.Value)))
            .ToList();

        Assert.NotEmpty(summaries);
        Assert.All(summaries, s => Assert.DoesNotContain("role=", s.Tag, StringComparison.Ordinal));
        Assert.All(summaries.Select(s => s.File).Distinct(), file =>
            Assert.Contains("<div role=\"alert\"><ValidationSummary/></div>",
                File.ReadAllText(Directory.EnumerateFiles(account, file, SearchOption.AllDirectories).Single()), StringComparison.Ordinal));
    }

    [Fact]
    public void ZA128_every_label_on_the_account_pages_points_at_the_id_of_a_box_on_the_same_page()
    {
        var account = Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Account");
        var problems = new List<string>();
        foreach (var file in Directory.EnumerateFiles(account, "*.razor", SearchOption.AllDirectories))
        {
            var source = File.ReadAllText(file);
            foreach (Match label in Regex.Matches(source, "<label[^>]*\\bfor=\"(?<for>[^\"]+)\""))
            {
                var target = label.Groups["for"].Value;
                if (!source.Contains($"id=\"{target}\"", StringComparison.Ordinal))
                {
                    problems.Add($"{Path.GetFileName(file)}: <label for=\"{target}\"> has no id=\"{target}\"");
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public async Task The_global_settings_fields_are_named_by_their_labels_and_described_by_their_help()
    {
        var html = await AdminRenderer.RenderAsync<GlobalSettingsPage>(services =>
        {
            services.AddRadzenComponents();
            services.AddSingleton(Microsoft.Extensions.Options.Options.Create(new ZauberSettings()));
            services.AddSingleton(GlobalDataService(null));
        });

        // The first tab: the site name's label is its box's <label for>, and its help describes the box
        Assert.Contains("for=\"globalSettingsSiteName\"", html, StringComparison.Ordinal);
        Assert.Contains("name=\"globalSettingsSiteName\"", html, StringComparison.Ordinal);
        Assert.Contains("aria-describedby=\"globalSettingsSiteNameDescription\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"globalSettingsSiteNameDescription\"", html, StringComparison.Ordinal);
        // The API keys' boxes and buttons are a group named by the row, and its add button has a name
        Assert.Contains("aria-labelledby=\"globalSettingsApiKeysLabel\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"globalSettingsApiKeysLabel\"", html, StringComparison.Ordinal);
        Assert.Contains("aria-label=\"Add the key\"", html, StringComparison.Ordinal);
    }

    private static IDataService GlobalDataService(GlobalSettings? settings) =>
        Fake<IDataService>.Create((method, _) => method.Name switch
        {
            nameof(IDataService.GetGlobalDataAsync) => Task.FromResult<GlobalData?>(settings == null
                ? null
                : new GlobalData { Alias = ZauberCMS.Core.Constants.GlobalSettings, Data = JsonSerializer.Serialize(settings) }),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        });

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ZauberCMS.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("ZauberCMS.sln not found above the test output.");
    }
}

/// <summary>
/// ZA-194: with registration off (<c>GlobalSettings.AllowRegistration</c>), the registration page showed the site's
/// not-found view inside the account layout; it is shown as EntryPage shows it, in the view's own layout. These
/// tests set the assemblies discovery scans (a static list), so they do not run beside other tests.
/// </summary>
[Collection(ScannedAssembliesCollection.Name)]
public class RegistrationOffLayoutTests
{
    [Fact]
    public async Task ZA194_with_registration_off_the_not_found_view_is_shown_in_its_own_layout_not_the_account_layout()
    {
        var html = await RenderRegisterAsync(typeof(NotFound404).FullName);

        // NotFound404, in its own layout (BlankLayout); the site's account layout is not there
        Assert.Contains("<h1 class=\"zauber-page-title\">We can&#x27;t find that page</h1>", html, StringComparison.Ordinal);
        Assert.Contains("id=\"blazor-error-ui\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain(SiteAccountLayout.Marker, html, StringComparison.Ordinal);
        Assert.DoesNotContain(">Page not found</h1>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task With_registration_off_and_no_not_found_view_the_plain_heading_stays_in_the_account_layout()
    {
        var html = await RenderRegisterAsync(null);

        Assert.Contains(SiteAccountLayout.Marker, html, StringComparison.Ordinal);
        Assert.Contains("<h1 class=\"zauber-page-title\">Page not found</h1>", html, StringComparison.Ordinal);
    }

    private static async Task<string> RenderRegisterAsync(string? notFoundComponent)
    {
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(Register).Assembly, typeof(SiteAccountLayout).Assembly]);
        try
        {
            var settings = new ZauberSettings { NotFoundComponent = notFoundComponent };
            settings.Identity.AccountLayout = typeof(SiteAccountLayout).FullName;

            return await AdminRenderer.RenderAsync<Register>(services =>
            {
                services.AddSingleton(Microsoft.Extensions.Options.Options.Create(settings));
                services.AddSingleton(Fake<IDataService>.Create((method, _) => method.Name switch
                {
                    nameof(IDataService.GetGlobalDataAsync) => Task.FromResult<GlobalData?>(new GlobalData
                    {
                        Alias = ZauberCMS.Core.Constants.GlobalSettings,
                        Data = JsonSerializer.Serialize(new GlobalSettings { AllowRegistration = false })
                    }),
                    _ => throw new InvalidOperationException($"{method.Name} was not expected")
                }));
                services.AddSingleton<ExtensionManager>();
                services.AddSingleton<LayoutResolverService>();
                services.AddSingleton<ProviderService>();
                services.AddSingleton<IdentityRedirectManager>();
                services.AddSingleton<AuthenticationStateProvider>(new SignedOut());
                services.AddSingleton(Fake<IFormProtectionService>.Create((method, _) =>
                    throw new InvalidOperationException($"{method.Name} was not expected")));
            });
        }
        finally
        {
            AssemblyManager.SetAssemblies(previous);
        }
    }

    /// <summary>A site's own account layout (Zauber:Identity:AccountLayout), found by discovery: public.</summary>
    public sealed class SiteAccountLayout : LayoutComponentBase, IAccountLayout
    {
        public const string Marker = "site-account-layout";

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "div");
            builder.AddAttribute(1, "class", Marker);
            builder.AddContent(2, Body);
            builder.CloseElement();
        }
    }

    private sealed class SignedOut : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));
    }
}

/// <summary>Tests that change the assemblies discovery scans (<c>AssemblyManager</c>) run on their own.</summary>
[CollectionDefinition(ScannedAssembliesCollection.Name, DisableParallelization = true)]
public sealed class ScannedAssembliesCollection
{
    public const string Name = "Scanned assemblies";
}
