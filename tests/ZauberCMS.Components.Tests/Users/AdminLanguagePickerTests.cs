using System.Globalization;
using System.Security.Claims;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Admin.UsersSection;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Languages;
using ZauberCMS.Core.Languages.Interfaces;
using ZauberCMS.Core.Membership.Models;

namespace ZauberCMS.Components.Tests.Users;

/// <summary>
/// The admin language picker of the user page and "Your account" (Roadmap D180, D181): "Default (…)" first, then the
/// languages by their native names, and the user's choice selected.
/// </summary>
public class AdminLanguagePickerTests
{
    [Fact]
    public async Task D181_the_picker_offers_the_default_then_each_language_by_its_native_name()
    {
        var user = new User();
        user.SetAdminLanguage("fr");

        var html = await RenderAsync(user);

        // In the list (the selected one is also the box's label, before it)
        var list = html[html.IndexOf("role=\"listbox\"", StringComparison.Ordinal)..];
        var defaultAt = list.IndexOf("Default (English (United States))", StringComparison.Ordinal);
        var frenchAt = list.IndexOf("Français", StringComparison.Ordinal);
        Assert.True(defaultAt >= 0, html);
        Assert.True(frenchAt > defaultAt, html);
        Assert.Contains("Admin language", html);
        Assert.Contains("value=\"fr\"", html); // the user's choice is the selected one
    }

    [Fact]
    public async Task D181_a_stored_language_that_is_not_listed_shows_as_the_default_and_is_left_as_it_is()
    {
        var user = new User();
        user.SetAdminLanguage("de");

        var html = await RenderAsync(user);

        Assert.DoesNotContain("Deutsch", html);
        // The box shows the default as its value, not only as one of the choices
        Assert.Contains("value=\"\"", html);
        Assert.Contains("rz-dropdown-label rz-inputtext\">Default (English (United States))<", html);
        Assert.Equal("de", user.GetAdminLanguage());
    }

    [Fact]
    public async Task ZA334_a_language_service_that_fails_costs_the_list_not_the_page_round_it()
    {
        var user = new User();
        user.SetAdminLanguage("fr");
        var caught = new List<Exception>();

        var html = System.Net.WebUtility.HtmlDecode(await AdminRenderer.RenderAsync<AdminLanguagePicker>(
            services => services.AddSingleton<IAdminLanguageService>(new Failing()),
            new Dictionary<string, object?> { [nameof(AdminLanguagePicker.User)] = user }, caught));

        Assert.Contains("The admin languages could not be listed", html);
        Assert.Empty(caught);
        Assert.Equal("fr", user.GetAdminLanguage());
    }

    [Fact]
    public async Task The_box_is_named_and_described_by_the_caption_it_is_given()
    {
        // D152: a drop-down is named by aria-label; a caption that explains the box is its aria-describedby
        var html = System.Net.WebUtility.HtmlDecode(await AdminRenderer.RenderAsync<AdminLanguagePicker>(
            services => services.AddSingleton<IAdminLanguageService>(new TwoLanguages()),
            new Dictionary<string, object?>
            {
                [nameof(AdminLanguagePicker.User)] = new User(),
                [nameof(AdminLanguagePicker.DescribedBy)] = "language-caption"
            }));
        var box = html[..html.IndexOf("role=\"listbox\"", StringComparison.Ordinal)];

        Assert.Contains("aria-label=\"Admin language\"", box);
        Assert.Contains("aria-describedby=\"language-caption\"", box);
        Assert.DoesNotContain("aria-describedby", await RenderAsync(new User()));
    }

    // As the browser reads it: Radzen writes "Français" as "Fran&#xE7;ais"
    private static async Task<string> RenderAsync(User user) => System.Net.WebUtility.HtmlDecode(await
        AdminRenderer.RenderAsync<AdminLanguagePicker>(
            services => services.AddSingleton<IAdminLanguageService>(new TwoLanguages()),
            new Dictionary<string, object?> { [nameof(AdminLanguagePicker.User)] = user }));

    // A site's own service with a bug in it
    private sealed class Failing : IAdminLanguageService
    {
        public CultureInfo DefaultLanguage => throw new InvalidOperationException("broken");

        public IReadOnlyList<CultureInfo> GetLanguages() => throw new InvalidOperationException("broken");

        public CultureInfo? FindLanguage(string? cultureName) => throw new InvalidOperationException("broken");

        public Task<CultureInfo> GetLanguageAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("broken");
    }

    private sealed class TwoLanguages : IAdminLanguageService
    {
        public CultureInfo DefaultLanguage { get; } = CultureInfo.GetCultureInfo("en-US");

        public IReadOnlyList<CultureInfo> GetLanguages() =>
            [DefaultLanguage, CultureInfo.GetCultureInfo("fr")];

        public CultureInfo? FindLanguage(string? cultureName) => GetLanguages()
            .FirstOrDefault(x => string.Equals(x.Name, cultureName, StringComparison.OrdinalIgnoreCase));

        public Task<CultureInfo> GetLanguageAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default) =>
            Task.FromResult(DefaultLanguage);
    }
}
