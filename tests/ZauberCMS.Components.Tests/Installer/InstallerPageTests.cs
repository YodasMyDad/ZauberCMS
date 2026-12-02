using System.Text.Json;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Installer.Components;
using ZauberCMS.Core.Installer.Models;

namespace ZauberCMS.Components.Tests.Installer;

/// <summary>
/// R8.5 installer markup, controls, notices and rail step states (<c>account/j05-a</c>–<c>j05-o</c>).
/// </summary>
public class InstallerPageTests
{
    private static async Task<IDocument> RenderDocumentAsync(InstallerPageModel model)
    {
        var html = await AdminRenderer.RenderAsync<InstallerPage>(
            _ => { },
            new Dictionary<string, object?> { [nameof(InstallerPage.Model)] = model });
        return new HtmlParser().ParseDocument(html);
    }

    private static string[] RailStates(IDocument document) =>
        document.QuerySelectorAll("ol.steps > li")
            .Select(li => li.GetAttribute("data-state") ?? string.Empty)
            .ToArray();

    [Fact]
    public async Task Message_pages_show_the_right_step_states()
    {
        // j05-l: "Installed with warnings" sets MessageIsProblem = true, but the site IS installed:
        // every step in the rail must be done, none current, and every step carries the hidden ", done" suffix.
        var warnings = await RenderDocumentAsync(new InstallerPageModel
        {
            Step = InstallerStep.Message,
            IsInstalled = true,
            MessageTitle = "ZauberCMS is installed, but not everything went well",
            MessageIsProblem = true,
            MessageLines = ["The starter content could not be installed."],
            MessageLinkText = "Open the admin",
            MessageLinkUrl = "/admin",
            ConfiguredDatabase = "SQLite"
        });
        Assert.Equal(["done", "done", "done", "done", "done"], RailStates(warnings));
        Assert.Empty(warnings.QuerySelectorAll("ol.steps > li[aria-current]"));
        Assert.All(warnings.QuerySelectorAll("ol.steps > li [data-done-text]"), span =>
        {
            Assert.False(span.HasAttribute("hidden"));
            Assert.Equal(", done", span.TextContent);
        });

        // j05-m: "The database cannot be used": Database current, rest to do
        var unusable = await RenderDocumentAsync(new InstallerPageModel
        {
            Step = InstallerStep.Message,
            MessageTitle = "The database cannot be used",
            MessageIsProblem = true,
            MessageLines = ["Could not open database."],
            MessageLinkText = "Try again",
            MessageLinkUrl = "/install"
        });
        Assert.Equal(["current", "todo", "todo", "todo", "todo"], RailStates(unusable));
        Assert.Equal("step", unusable.QuerySelectorAll("ol.steps > li")[0].GetAttribute("aria-current"));

        // j05-n (no database yet): "Too many attempts": Database current, rest to do
        var rateLimitedNoDb = await RenderDocumentAsync(new InstallerPageModel
        {
            Step = InstallerStep.Message,
            MessageTitle = "Too many attempts",
            MessageIsProblem = false,
            MessageLines = ["Wait a few minutes, then open the installer again."],
            MessageLinkText = "Back to the installer",
            MessageLinkUrl = "/install"
        });
        Assert.Equal(["current", "todo", "todo", "todo", "todo"], RailStates(rateLimitedNoDb));

        // j05-n (database already configured): "Too many attempts": Database done, remaining steps still to do
        var rateLimitedWithDb = await RenderDocumentAsync(new InstallerPageModel
        {
            Step = InstallerStep.Message,
            MessageTitle = "Too many attempts",
            MessageIsProblem = false,
            MessageLines = ["Wait a few minutes, then open the installer again."],
            MessageLinkText = "Back to the installer",
            MessageLinkUrl = "/install",
            ConfiguredDatabase = "SQLite"
        });
        Assert.Equal(["done", "todo", "todo", "todo", "todo"], RailStates(rateLimitedWithDb));
        Assert.Empty(rateLimitedWithDb.QuerySelectorAll("ol.steps > li[aria-current]"));
    }

    [Fact]
    public async Task Failed_connection_test_is_an_alert_and_success_is_a_status()
    {
        var failed = await RenderDocumentAsync(new InstallerPageModel
        {
            Step = InstallerStep.Database,
            TestResult = new DatabaseTestResult(false, false, "Could not connect: host unreachable")
        });
        var failNotice = failed.QuerySelector(".notice.bad");
        Assert.NotNull(failNotice);
        Assert.Equal("alert", failNotice.GetAttribute("role"));

        var passed = await RenderDocumentAsync(new InstallerPageModel
        {
            Step = InstallerStep.Database,
            TestResult = new DatabaseTestResult(true, true, "Connected to the database \"FenwickHale\".")
        });
        var okNotice = passed.QuerySelector(".notice.good");
        Assert.NotNull(okNotice);
        Assert.Equal("status", okNotice.GetAttribute("role"));
    }

    [Fact]
    public async Task Setup_step_uses_in_box_password_toggle_help_under_labels_and_busy_install_button()
    {
        var doc = await RenderDocumentAsync(new InstallerPageModel
        {
            Step = InstallerStep.Setup,
            ConfiguredDatabase = "SQLite",
            PasswordRules = "At least 8 characters.",
            Languages = [new InstallerOption("en-GB", "English (United Kingdom)")],
            StarterKits = [new InstallerOption("", "An empty site", "No pages.")]
        });

        // Password toggle is an in-box icon button with aria-controls and localised labels
        var toggle = doc.QuerySelector("button.pw-toggle[data-reveal=\"admin-password\"]");
        Assert.NotNull(toggle);
        Assert.Equal("admin-password", toggle.GetAttribute("aria-controls"));
        Assert.Equal("Show password", toggle.GetAttribute("aria-label"));
        Assert.Equal("Hide password", toggle.GetAttribute("data-hide"));

        // Help sits directly under the label, before the input
        var nameChildren = doc.QuerySelector("#admin-name")!.ParentElement!.Children;
        Assert.Equal("LABEL", nameChildren[0].TagName);
        Assert.Equal("hint", nameChildren[1].ClassName);
        Assert.Equal("INPUT", nameChildren[2].TagName);

        // Busy Install button carries the Installing… face (guide §6.1)
        var installBtn = doc.QuerySelector("section[data-pane=\"review\"] button[type=\"submit\"]");
        Assert.NotNull(installBtn);
        Assert.Contains("Install ZauberCMS", installBtn.QuerySelector(".btn-face-idle")!.TextContent);
        Assert.Contains("Installing…", installBtn.QuerySelector(".btn-face-busy")!.TextContent);
    }

    [Fact]
    public async Task Existing_site_path_shows_three_steps_in_the_rail()
    {
        var doc = await RenderDocumentAsync(new InstallerPageModel
        {
            Step = InstallerStep.Setup,
            ConfiguredDatabase = "SQLite",
            ExistingSite = new ExistingSite { Name = "Fenwick Hale Architects", PageCount = 42 }
        });

        var items = doc.QuerySelectorAll("ol.steps > li");
        Assert.Equal(3, items.Length);
        Assert.Equal(["done", "current", "todo"], RailStates(doc));
        Assert.Equal("step", items[1].GetAttribute("aria-current"));
    }

    // ZA-1483: every --zauber-* token emitted in InstallerAssets.Css must match Docs/ui-ux/tokens/tokens.json
    // across light, explicit dark, and system prefers-color-scheme dark blocks.
    [Fact]
    public void ZA1483_installer_css_tokens_match_tokens_json()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ZauberCMS.sln")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory.FullName, "Docs", "ui-ux", "tokens", "tokens.json")));
        var light = json.RootElement.GetProperty("light").EnumerateObject()
            .ToDictionary(p => "--zauber-" + p.Name, p => p.Value.GetString()!, StringComparer.Ordinal);
        var dark = json.RootElement.GetProperty("dark").EnumerateObject()
            .ToDictionary(p => "--zauber-" + p.Name, p => p.Value.GetString()!, StringComparer.Ordinal);

        // Exclude the reduced-motion override block (ZA-1552: zeros motion tokens on :root) when checking light/dark token parity
        var cssForTokenParity = Regex.Replace(
            InstallerAssets.Css,
            @"@media\s*\(\s*prefers-reduced-motion\s*:\s*reduce\s*\)\s*\{(?:[^{}]|\{[^{}]*\})*\}",
            string.Empty);

        var blocks = Regex.Matches(cssForTokenParity, @"(?<selector>:root[^{]*)\{(?<body>[^{}]*)\}")
            .Where(m => Regex.IsMatch(m.Groups["body"].Value, @"--zauber-[a-z0-9-]+\s*:"))
            .ToList();
        Assert.Equal(3, blocks.Count);
        Assert.Equal(":root", blocks[0].Groups["selector"].Value.Trim());
        Assert.Equal(":root[data-zauber-theme=\"dark\"]", blocks[1].Groups["selector"].Value.Trim());
        Assert.Equal(":root:not([data-zauber-theme=\"light\"])", blocks[2].Groups["selector"].Value.Trim());

        static void AssertTokensMatch(string body, Dictionary<string, string> expected, string blockName)
        {
            var mismatches = new List<string>();
            foreach (Match m in Regex.Matches(body, @"(?<name>--zauber-[a-z0-9-]+)\s*:\s*(?<val>[^;]+);"))
            {
                var name = m.Groups["name"].Value;
                var val = Regex.Replace(m.Groups["val"].Value.Trim(), @"\s+", " ");
                if (!expected.TryGetValue(name, out var want))
                {
                    mismatches.Add($"{blockName}: {name} does not exist in tokens.json");
                }
                else if (val != want)
                {
                    mismatches.Add($"{blockName}: {name} = '{val}', expected '{want}'");
                }
            }

            Assert.True(mismatches.Count == 0, string.Join("\n", mismatches));
        }

        AssertTokensMatch(blocks[0].Groups["body"].Value, light, "light");
        AssertTokensMatch(blocks[1].Groups["body"].Value, dark, "dark");
        AssertTokensMatch(blocks[2].Groups["body"].Value, dark, "system-dark");
    }
}
