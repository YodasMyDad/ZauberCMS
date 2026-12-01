using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Accessibility;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.Keyboard;

namespace ZauberCMS.Admin.E2E.Snapshots;

/// <summary>
/// The "before" picture of today's admin (UI redesign R0.2): every screen in <see cref="Screens"/> at each width, in
/// the light and dark theme, with an axe-core WCAG 2.2 AA report and a keyboard baseline, written to the artefact
/// folder (<see cref="Artifacts"/>). Nothing is compared: later phases capture the same set and pair it with this one.
/// Gated, as the SQL Server tests are: it runs only with <c>ZAUBER_E2E_SNAPSHOTS=1</c>.
/// <list type="bullet">
/// <item><c>screens/{id}-{name}__{theme}-{width}.png</c>: the window (moving data masked, see <see cref="Masks"/>);</item>
/// <item><c>axe/{id}-{name}__{theme}-{width}.json</c> at <see cref="AxeWidths"/>, and <c>axe-summary.json</c> / <c>.md</c>;</item>
/// <item><c>keyboard/{id}-{name}__{theme}.json</c> at 1440, and <c>keyboard-summary.txt</c>;</item>
/// <item><c>manifest.json</c>: the run (when, widths, themes, screens) and every file it wrote.</item>
/// </list>
/// </summary>
[Collection(SnapshotCollection.Name)]
public class BaselineSnapshotTests(AdminSite site, BaselineRun run) : IClassFixture<BaselineRun>
{
    /// <summary>The widths (and the window height used with each): phone, tablet and the three desktop widths.</summary>
    public static readonly (int Width, int Height)[] Widths = [(390, 844), (768, 1024), (1280, 800), (1440, 900), (1920, 1080)];

    public static readonly int[] AxeWidths = [390, 1440];

    public const int KeyboardWidth = 1440;

    public static readonly string[] Themes = ["light", "dark"];

    public static TheoryData<string> AllScreens => new(Screens.All.Select(s => s.FileName));

    [Theory]
    [MemberData(nameof(AllScreens))]
    public async Task Captures_the_screen(string screenName)
    {
        Assert.SkipUnless(Artifacts.SnapshotsEnabled, Artifacts.SkipReason);
        var screen = Screens.All.Single(s => s.FileName == screenName);
        var failures = new List<string>();

        foreach (var theme in Themes)
        {
            var dark = theme == "dark";
            await using var context = await site.NewContextAsync(signedIn: screen.SignedIn, dark: dark);

            await CaptureKeyboardAsync(context, screen, theme, failures);
            foreach (var (width, height) in Widths)
            {
                await CaptureAsync(context, screen, theme, width, height, failures);
            }
        }

        Assert.True(failures.Count == 0, $"{screen}:\n" + string.Join("\n", failures) + "\nSite log:\n" + site.LogTail(20));
    }

    private async Task CaptureAsync(IBrowserContext context, Screen screen, string theme, int width, int height,
        List<string> failures)
    {
        var shot = $"{screen.FileName}__{theme}-{width}";
        var page = await NewPageAsync(context, width, height);
        try
        {
            await page.GotoAsync(screen.Path(site.Data));
            await screen.Prepare(page, site.Data);
            if (theme == "dark" && !await AdminThemes.IsDarkAsync(page))
            {
                throw new InvalidOperationException(
                    $"The page is not dark: the site ignored the {AdminThemes.CookieName} cookie \"{AdminThemes.DarkThemeName}\" (AdminThemes.DarkThemeName).");
            }

            await page.Mouse.MoveAsync(0, 0);
            var masks = await Masks.MarkAsync(page);
            var path = run.File("screens", shot + ".png");
            await page.ScreenshotAsync(new PageScreenshotOptions
            {
                Path = path,
                // The window, as the mock-ups are drawn: a full-page shot resizes the window, and the admin's
                // responsive sidebar opens again on a resize
                Animations = ScreenshotAnimations.Disabled,
                Caret = ScreenshotCaret.Hide,
                Mask = masks
            });
            run.Written(path);

            if (AxeWidths.Contains(width))
            {
                var violations = await AxeReport.RunAsync(page);
                run.AddAxe(screen, theme, width, violations);
                run.WriteJson(Path.Combine("axe", shot + ".json"), new { screen = screen.FileName, theme, width, violations });
            }
        }
        catch (Exception ex) when (ex is PlaywrightException or TimeoutException or InvalidOperationException)
        {
            failures.Add($"{shot}: {ex.Message.Split('\n')[0]}");
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = run.File("failed", shot + ".png") });
        }
        finally
        {
            await page.CloseAsync();
        }
    }

    /// <summary>Tab through a freshly loaded page (before the screen's own actions), once per theme.</summary>
    private async Task CaptureKeyboardAsync(IBrowserContext context, Screen screen, string theme, List<string> failures)
    {
        var name = $"{screen.FileName}__{theme}";
        var page = await NewPageAsync(context, KeyboardWidth, 900);
        try
        {
            await page.GotoAsync(screen.Path(site.Data));
            if (screen.SignedIn)
            {
                await AdminPage.WaitForShellAsync(page);
            }

            await AdminPage.WaitForLoadedAsync(page);
            var (stops, ended) = await KeyboardWalk.RunAsync(page);
            run.AddKeyboard(name, stops, ended);
            run.WriteJson(Path.Combine("keyboard", name + ".json"), new { screen = screen.FileName, theme, width = KeyboardWidth, ended, stops });
        }
        catch (Exception ex) when (ex is PlaywrightException or TimeoutException or InvalidOperationException)
        {
            failures.Add($"{name} keyboard: {ex.Message.Split('\n')[0]}");
        }
        finally
        {
            await page.CloseAsync();
        }
    }

    private static async Task<IPage> NewPageAsync(IBrowserContext context, int width, int height)
    {
        var page = await context.NewPageAsync();
        await page.SetViewportSizeAsync(width, height);
        // A page left with unsaved changes asks before it unloads: leave
        page.Dialog += (_, dialog) => _ = dialog.AcceptAsync();
        return page;
    }
}

/// <summary>
/// One run of <see cref="BaselineSnapshotTests"/>: the artefact folder, what was written, and the axe and keyboard
/// results, summarised when the run ends (<c>axe-summary.*</c>, <c>keyboard-summary.txt</c>, <c>manifest.json</c>).
/// </summary>
public sealed class BaselineRun : IDisposable
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private readonly ConcurrentBag<string> _written = [];
    private readonly ConcurrentBag<(string Screen, string Theme, int Width, List<AxeViolation> Violations)> _axe = [];
    private readonly ConcurrentDictionary<string, (List<FocusStop> Stops, string Ended)> _keyboard = new(StringComparer.Ordinal);
    private readonly DateTimeOffset _started = DateTimeOffset.UtcNow;

    public string Folder { get; } = Artifacts.SnapshotsEnabled ? Artifacts.Folder : "";

    public string File(string subfolder, string name)
    {
        var folder = Path.Combine(Folder, subfolder);
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, name);
    }

    public void Written(string path) => _written.Add(Path.GetRelativePath(Folder, path).Replace('\\', '/'));

    public void WriteJson(string relativePath, object value)
    {
        var path = Path.Combine(Folder, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllText(path, JsonSerializer.Serialize(value, Json));
        Written(path);
    }

    public void AddAxe(Screen screen, string theme, int width, List<AxeViolation> violations) =>
        _axe.Add((screen.FileName, theme, width, violations));

    public void AddKeyboard(string name, List<FocusStop> stops, string ended) => _keyboard[name] = (stops, ended);

    public void Dispose()
    {
        if (!Artifacts.SnapshotsEnabled || _written.IsEmpty)
        {
            return;
        }

        WriteAxeSummary();
        WriteKeyboardSummary();
        WriteJson("manifest.json", new
        {
            started = _started,
            finished = DateTimeOffset.UtcNow,
            widths = BaselineSnapshotTests.Widths.Select(w => w.Width),
            themes = BaselineSnapshotTests.Themes,
            axeWidths = BaselineSnapshotTests.AxeWidths,
            axeTags = AxeReport.Tags,
            keyboardWidth = BaselineSnapshotTests.KeyboardWidth,
            screens = Screens.All.Select(s => s.FileName),
            files = _written.Order(StringComparer.Ordinal)
        });
    }

    // Per rule: the screens it fails on (any theme or width), and its nodes in each theme/width
    private void WriteAxeSummary()
    {
        var rules = _axe
            .SelectMany(r => r.Violations.Select(v => (r.Screen, r.Theme, r.Width, Violation: v)))
            .GroupBy(x => x.Violation.Rule, StringComparer.Ordinal)
            .Select(g => new
            {
                rule = g.Key,
                impact = g.First().Violation.Impact,
                help = g.First().Violation.Help,
                screens = g.Select(x => x.Screen).Distinct().Order(StringComparer.Ordinal).ToList(),
                nodes = g.GroupBy(x => $"{x.Theme}-{x.Width}")
                    .ToDictionary(t => t.Key, t => t.Sum(x => x.Violation.Nodes.Count))
            })
            .OrderByDescending(r => r.screens.Count).ThenBy(r => r.rule, StringComparer.Ordinal)
            .ToList();
        WriteJson("axe-summary.json", new { tags = AxeReport.Tags, screensChecked = _axe.Select(a => a.Screen).Distinct().Count(), rules });

        var md = new StringBuilder();
        md.AppendLine(CultureInfo.InvariantCulture, $"# Axe baseline ({string.Join(", ", AxeReport.Tags)})");
        md.AppendLine();
        md.AppendLine(CultureInfo.InvariantCulture,
            $"{_axe.Select(a => a.Screen).Distinct().Count()} screens, light and dark, at {string.Join(" and ", BaselineSnapshotTests.AxeWidths)}px.");
        md.AppendLine();
        md.AppendLine("| Rule | Impact | Screens | Nodes (light 1440 / dark 1440 / light 390 / dark 390) | Help |");
        md.AppendLine("|---|---|---|---|---|");
        foreach (var r in rules)
        {
            string N(string key) => r.nodes.TryGetValue(key, out var n) ? n.ToString(CultureInfo.InvariantCulture) : "0";
            md.AppendLine(CultureInfo.InvariantCulture,
                $"| `{r.rule}` | {r.impact} | {r.screens.Count} | {N("light-1440")} / {N("dark-1440")} / {N("light-390")} / {N("dark-390")} | {r.help} |");
        }

        md.AppendLine();
        foreach (var r in rules)
        {
            md.AppendLine(CultureInfo.InvariantCulture, $"- `{r.rule}`: {string.Join(", ", r.screens)}");
        }

        var path = Path.Combine(Folder, "axe-summary.md");
        System.IO.File.WriteAllText(path, md.ToString());
        Written(path);
    }

    private void WriteKeyboardSummary()
    {
        var text = new StringBuilder();
        text.AppendLine("Keyboard baseline: Tab from the top of each freshly loaded screen at 1440px.");
        text.AppendLine("Stops: total (header / sidebar / workspace / dialog). No indicator: focusing the stop changes neither its outline nor its box shadow, nor its parent's (a resting shadow does not count). Not compared: the element was gone when the focus left it.");
        text.AppendLine("A keyboard trap (Tab cannot leave a stop) is recorded, and the walk goes on from the next element by script.");
        text.AppendLine();
        foreach (var (name, (stops, ended)) in _keyboard.OrderBy(k => k.Key, StringComparer.Ordinal))
        {
            int Count(string region) => stops.Count(s => s.Region == region);
            var missing = stops.Where(s => s.Indicator == false).Select(s => $"{s.Index}:{s.Element}").ToList();
            var unknown = stops.Count(s => s.Indicator == null);
            var list = missing.Count > 0 ? $" [{string.Join(", ", missing)}]" : "";
            var traps = stops.Where(s => s.Note.StartsWith("keyboard trap", StringComparison.Ordinal))
                .Select(s => $"{s.Index}:{s.Element} \"{s.Name}\"").ToList();
            var trapText = traps.Count > 0 ? $"; KEYBOARD TRAP at {string.Join(", ", traps)}" : "";
            text.AppendLine(CultureInfo.InvariantCulture,
                $"{name}: {stops.Count} ({Count("header")} / {Count("sidebar")} / {Count("workspace")} / {Count("dialog")}); not :focus-visible {stops.Count(s => !s.FocusVisible)}; no indicator {missing.Count}{list}; not compared {unknown}{trapText}; ended: {ended}");
        }

        var path = Path.Combine(Folder, "keyboard-summary.txt");
        System.IO.File.WriteAllText(path, text.ToString());
        Written(path);
    }
}
