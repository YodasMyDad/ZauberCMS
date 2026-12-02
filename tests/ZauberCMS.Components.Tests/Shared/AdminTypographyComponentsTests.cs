using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Radzen;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Shared;

/// <summary>
/// Roadmap D361, D363 (Phase 10ui): the admin's shared page parts render one look whoever uses them, a plugin's page
/// too: a heading's tag is its place in the outline and its class its role, a page's title is its h1, a box's headline
/// an h2, the footer's Save and Cancel are the one wording and style, and the field pieces and message box use the
/// type roles and the theme's colours (Docs/AdminUI.md "Typography and page layout").
/// </summary>
public class AdminTypographyComponentsTests
{
    private static RenderFragment Text(string text) => builder => builder.AddContent(0, text);

    private static Task<string> RenderAsync<TComponent>(Dictionary<string, object?> parameters) where TComponent : IComponent =>
        AdminRenderer.RenderAsync<TComponent>(services => services.AddRadzenComponents(), parameters);

    [Theory]
    [InlineData(AdminHeadingRole.Page, null, "<h1 class=\"zauber-page-title\">")]
    [InlineData(AdminHeadingRole.Box, null, "<h2 class=\"zauber-box-title\">")]
    [InlineData(AdminHeadingRole.Group, null, "<h3 class=\"zauber-group-title\">")]
    [InlineData(AdminHeadingRole.Group, 4, "<h4 class=\"zauber-group-title\">")]
    [InlineData(AdminHeadingRole.Page, 2, "<h2 class=\"zauber-page-title\">")]
    public async Task A_heading_s_tag_is_its_level_and_its_class_its_role(AdminHeadingRole role, int? level, string expected)
    {
        var html = await RenderAsync<AdminHeading>(new()
        {
            [nameof(AdminHeading.Role)] = role,
            [nameof(AdminHeading.Level)] = level,
            [nameof(AdminHeading.ChildContent)] = Text("Name")
        });

        Assert.StartsWith(expected, html, StringComparison.Ordinal);
        Assert.EndsWith("Name</h" + expected[2] + ">", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_heading_keeps_its_id_and_adds_a_given_class_to_its_role_s()
    {
        var html = await RenderAsync<AdminHeading>(new()
        {
            [nameof(AdminHeading.Role)] = AdminHeadingRole.Group,
            [nameof(AdminHeading.ChildContent)] = Text("Email"),
            ["id"] = "current-user-email",
            ["class"] = "rz-sr-only"
        });

        Assert.Equal("<h3 id=\"current-user-email\" class=\"zauber-group-title rz-sr-only\">Email</h3>", html);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public async Task A_heading_level_outside_one_to_six_is_refused(int level)
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => RenderAsync<AdminHeading>(new()
        {
            [nameof(AdminHeading.Level)] = level,
            [nameof(AdminHeading.ChildContent)] = Text("x")
        }));
    }

    [Fact]
    public async Task A_page_header_s_title_is_the_page_s_h1_with_its_description_and_actions_in_one_row()
    {
        var html = await RenderAsync<AdminPageHeader>(new()
        {
            [nameof(AdminPageHeader.Title)] = "Global Settings",
            [nameof(AdminPageHeader.Description)] = "What every page shares",
            [nameof(AdminPageHeader.Icon)] = "settings",
            [nameof(AdminPageHeader.Actions)] = Text("ACTIONS")
        });

        Assert.Contains("<div class=\"zauber-page-header\">", html, StringComparison.Ordinal);
        Assert.Contains("<h1 class=\"zauber-page-title\">Global Settings</h1>", html, StringComparison.Ordinal);
        Assert.Contains("<p class=\"zauber-help\">What every page shares</p>", html, StringComparison.Ordinal);
        Assert.Contains("<div class=\"zauber-page-header-actions\">ACTIONS</div>", html, StringComparison.Ordinal);
        Assert.Contains(">settings</i>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task With_a_name_box_in_the_title_s_place_the_title_is_an_h1_for_screen_readers_only()
    {
        var html = await RenderAsync<AdminPageHeader>(new()
        {
            [nameof(AdminPageHeader.Title)] = "Home - Content",
            [nameof(AdminPageHeader.TitleContent)] = Text("NAME BOX")
        });

        Assert.Contains("<h1 class=\"zauber-page-title zauber-visually-hidden\">Home - Content</h1>NAME BOX", html, StringComparison.Ordinal);
        Assert.DoesNotContain("zauber-page-header-actions", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_box_is_a_card_whose_headline_is_an_h2_in_the_box_role()
    {
        var html = await RenderAsync<AdminBox>(new()
        {
            [nameof(AdminBox.Headline)] = "Recent activity",
            [nameof(AdminBox.HeaderActions)] = Text("MORE"),
            [nameof(AdminBox.ChildContent)] = Text("rows"),
            ["class"] = "rz-mt-4"
        });

        Assert.Contains("zauber-box rz-mt-4", html, StringComparison.Ordinal);
        Assert.Contains("rz-card", html, StringComparison.Ordinal);
        Assert.Contains("<div class=\"zauber-box-header\"><h2 class=\"zauber-box-title\">Recent activity</h2>MORE</div>rows",
            html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_box_s_headline_takes_the_level_its_place_needs_and_a_box_without_one_has_no_header()
    {
        var nested = await RenderAsync<AdminBox>(new()
        {
            [nameof(AdminBox.Headline)] = "Crops",
            [nameof(AdminBox.HeadlineLevel)] = 3
        });
        var plain = await RenderAsync<AdminBox>(new() { [nameof(AdminBox.ChildContent)] = Text("tabs") });

        Assert.Contains("<h3 class=\"zauber-box-title\">Crops</h3>", nested, StringComparison.Ordinal);
        Assert.DoesNotContain("zauber-box-header", plain, StringComparison.Ordinal);
        Assert.Contains("tabs", plain, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_footer_shows_save_and_cancel_only_when_given_with_the_one_wording()
    {
        var both = await RenderAsync<AdminFooterActions>(new()
        {
            [nameof(AdminFooterActions.Breadcrumb)] = Text("Website / Home"),
            [nameof(AdminFooterActions.ChildContent)] = Text("PREVIEW"),
            [nameof(AdminFooterActions.Save)] = EventCallback.Factory.Create<MouseEventArgs>(this, () => { }),
            [nameof(AdminFooterActions.Cancel)] = EventCallback.Factory.Create<MouseEventArgs>(this, () => { })
        });
        var none = await RenderAsync<AdminFooterActions>(new() { [nameof(AdminFooterActions.ChildContent)] = Text("DONE") });

        Assert.Contains("<div class=\"zauber-footer-actions-start\">Website / Home</div>", both, StringComparison.Ordinal);
        // The page's own buttons first, then Cancel (secondary: Base, outlined), then Save (primary: Primary, filled,
        // the save icon; guide §6.1, R1.4: Success is only Save and publish)
        var preview = both.IndexOf("PREVIEW", StringComparison.Ordinal);
        var cancel = both.IndexOf(">Cancel<", StringComparison.Ordinal);
        var save = both.IndexOf(">Save<", StringComparison.Ordinal);
        Assert.True(preview >= 0 && preview < cancel && cancel < save, both);
        Assert.Matches(@"<button[^>]*class=""[^""]*rz-variant-outlined[^""]*rz-base[^""]*""[^>]*>(?:(?!</button>)[\s\S])*>Cancel<", both);
        Assert.Matches(@"<button[^>]*class=""[^""]*rz-variant-filled[^""]*rz-primary[^""]*""[^>]*>(?:(?!</button>)[\s\S])*>Save<", both);
        Assert.DoesNotContain("rz-success", both, StringComparison.Ordinal);
        // No icon on Save: the mock-ups draw "Save" alone (s12-g, s11-a; RV-111)
        Assert.DoesNotContain(">save</i>", both, StringComparison.Ordinal);

        Assert.DoesNotContain(">Save<", none, StringComparison.Ordinal);
        Assert.DoesNotContain(">Cancel<", none, StringComparison.Ordinal);
        Assert.DoesNotContain("zauber-footer-actions-start", none, StringComparison.Ordinal);
    }

    // ZA-533: Radzen's busy button replaces its text with BusyText, which is empty unless set, so the button had no name
    [Fact]
    public async Task ZA533_a_busy_save_still_says_save()
    {
        var html = await RenderAsync<AdminFooterActions>(new()
        {
            [nameof(AdminFooterActions.Save)] = EventCallback.Factory.Create<MouseEventArgs>(this, () => { }),
            [nameof(AdminFooterActions.IsBusy)] = true
        });
        var submitting = await RenderAsync<AdminFooterActions>(new()
        {
            [nameof(AdminFooterActions.SaveSubmitsForm)] = true,
            [nameof(AdminFooterActions.IsBusy)] = true
        });

        Assert.Contains(">Save<", html, StringComparison.Ordinal);
        Assert.Contains(">Save<", submitting, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_field_s_name_alias_and_description_are_the_label_meta_and_help_roles_with_no_inline_type()
    {
        var html = await RenderAsync<PropertyInfo>(new()
        {
            [nameof(PropertyInfo.Name)] = "Site Name",
            [nameof(PropertyInfo.Alias)] = "siteName",
            [nameof(PropertyInfo.Description)] = "The name of the site",
            [nameof(PropertyInfo.For)] = "globalSettingsSiteName",
            [nameof(PropertyInfo.DescriptionId)] = "globalSettingsSiteNameDescription"
        });

        Assert.Contains("zauber-label", html, StringComparison.Ordinal);
        Assert.Contains("for=\"globalSettingsSiteName\"", html, StringComparison.Ordinal);
        Assert.Contains("<span class=\"zauber-meta\">siteName</span>", html, StringComparison.Ordinal);
        Assert.Contains("<span class=\"zauber-help\" id=\"globalSettingsSiteNameDescription\">The name of the site</span>", html,
            StringComparison.Ordinal);
        Assert.DoesNotContain("font-size", html, StringComparison.Ordinal);
        Assert.DoesNotContain("font-weight", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// ZA-670: the alias's lock and the "last updated" clocks were Radzen's IconStyle.Light, the light theme's lightest
    /// grey on white (about 1.1:1), so they could not be seen. They are the muted icon (the secondary text colour, well
    /// over WCAG 1.4.11's 3:1 in both themes) and hidden from screen readers beside their text.
    /// </summary>
    [Fact]
    public async Task ZA670_the_alias_lock_and_last_updated_icons_are_the_muted_icon_not_radzen_s_light_style()
    {
        var html = await RenderAsync<PropertyInfo>(new()
        {
            [nameof(PropertyInfo.Name)] = "Site Name",
            [nameof(PropertyInfo.Alias)] = "siteName",
            [nameof(PropertyInfo.For)] = "globalSettingsSiteName"
        });
        var icon = System.Text.RegularExpressions.Regex.Match(html, "<i [^>]*>lock_outline</i>").Value;
        Assert.Contains("zauber-icon-muted", icon, StringComparison.Ordinal);
        Assert.Contains("aria-hidden=\"true\"", icon, StringComparison.Ordinal);
        Assert.DoesNotContain("light", icon.Replace("lock_outline", ""), StringComparison.OrdinalIgnoreCase);

        // No admin markup uses Radzen's light icon style: on the light theme it is all but invisible
        var components = Path.Combine(RepositoryRoot(), "ZauberCMS.Components");
        var offenders = Directory.EnumerateFiles(components, "*.razor", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(f => File.ReadAllText(f).Contains("IconStyle.Light", StringComparison.Ordinal))
            .Select(f => Path.GetRelativePath(components, f))
            .ToList();
        Assert.True(offenders.Count == 0, "IconStyle.Light in: " + string.Join(", ", offenders));
        // (The content type editor's lock is a button since R5.1, its icon the button's: ContentTypeWorkspaceTests)
        foreach (var page in new[] { "Admin/ContentSection/ContentEditor.razor", "Admin/UsersSection/UserEditor.razor" })
        {
            // (the user page's at the small icon size, its band 80px as p04-b draws: ZA-1254)
            Assert.Matches("<RadzenIcon Icon=\"(schedule|lock_outline)\" class=\"zauber-icon-sm zauber-icon-muted( zauber-users-meta-icon)?\" aria-hidden=\"true\"/>",
                File.ReadAllText(Path.Combine(components, page)));
        }
    }

    [Theory]
    [InlineData(AlertType.Error, "zauber-alert-error", "Error:")]
    [InlineData(AlertType.Success, "zauber-alert-success", "Success:")]
    [InlineData(AlertType.Warning, "zauber-alert-warning", "Warning:")]
    [InlineData(AlertType.Info, "zauber-alert-info", "Information:")]
    public async Task ZA511_a_message_box_is_in_the_theme_s_colours_and_says_its_kind(AlertType type, string kindClass, string kind)
    {
        var html = await RenderAsync<TailwindAlert>(new()
        {
            [nameof(TailwindAlert.Type)] = type,
            [nameof(TailwindAlert.Title)] = "Not saved",
            [nameof(TailwindAlert.DefaultMessage)] = "The name is taken",
            [nameof(TailwindAlert.Messages)] = new List<string> { "One", "Two" }
        });

        Assert.Contains($"<div class=\"zauber-alert {kindClass}\">", html, StringComparison.Ordinal);
        Assert.Contains($"<span class=\"zauber-visually-hidden\">{kind}", html, StringComparison.Ordinal);
        Assert.Contains("<div class=\"zauber-alert-text\">The name is taken</div>", html, StringComparison.Ordinal);
        Assert.Contains("<li>Two</li>", html, StringComparison.Ordinal);
        // No Tailwind palette (bg-red-50, text-red-800): it stayed light in the dark theme
        Assert.DoesNotMatch(@"(bg|text)-(red|green|yellow|blue|gray)-\d", html);
    }

    // ZA-1010: the notice's icon is Material Symbols' outlined glyph of its tone, as the mock-ups draw it (.zauber-alert
    // > .rzi: c11-b's info, e11-a's warning, 03's error), not a filled Heroicons path
    [Theory]
    [InlineData(AlertType.Error, "error")]
    [InlineData(AlertType.Success, "check_circle")]
    [InlineData(AlertType.Warning, "warning")]
    [InlineData(AlertType.Info, "info")]
    public async Task ZA1010_a_notice_s_icon_is_the_outlined_glyph_of_its_tone(AlertType type, string glyph)
    {
        var html = await RenderAsync<TailwindAlert>(new()
        {
            [nameof(TailwindAlert.Type)] = type,
            [nameof(TailwindAlert.Title)] = "Access is set on Client area"
        });

        Assert.Matches($"<i [^>]*class=\"notranslate rzi zauber-alert-icon\"[^>]*>{glyph}</i>", html);
        Assert.Matches("<i [^>]*aria-hidden=\"true\"", html);
        Assert.DoesNotContain("<svg", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ZA518_the_new_site_page_is_the_account_card_s_title_and_text_in_the_theme_s_colours()
    {
        var html = await RenderAsync<ZauberCMS.Components.Pages.NewSite>(new());

        Assert.Contains("<h1 class=\"zauber-page-title\">", html, StringComparison.Ordinal);
        // R8.4 (j08-c): BlankLayout carries the Zauber mark, so NewSite drops its separate 4rem logo and renders
        // "Go to the admin" as a primary button plus the documentation link with "(opens in a new tab)"
        Assert.DoesNotContain("class=\"zauber-account-logo\"", html, StringComparison.Ordinal);
        Assert.Contains("rz-variant-filled rz-primary", html, StringComparison.Ordinal);
        Assert.Contains("(opens in a new tab)", html, StringComparison.Ordinal);
        // RadzenIcon emits an empty style="" attribute; no inline CSS rules are rendered
        Assert.DoesNotMatch("style=\"[^\"]+\"", html);
        // It filled the window with a picture and a white box, which the account card squeezed (and the dark theme
        // made light text on white)
        Assert.DoesNotContain("full-page", html, StringComparison.Ordinal);
        Assert.DoesNotContain("centered-div", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ZA513_an_editor_row_s_line_is_the_theme_s_border()
    {
        var html = await RenderAsync<EditorRow>(new() { [nameof(EditorRow.CentreColumn)] = Text("input") });

        Assert.Contains("zauber-prop", html, StringComparison.Ordinal);
        Assert.DoesNotContain("#e3e3e3", html, StringComparison.Ordinal);
    }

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
