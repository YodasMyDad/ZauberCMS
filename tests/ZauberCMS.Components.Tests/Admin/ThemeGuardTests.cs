using System.Text.Json;
using System.Text.RegularExpressions;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The admin's theme files (UI redesign R1.2, Roadmap D506; Docs/ui-ux/UI-UX-GUIDE.md §5): <c>zauber-theme.css</c> is
/// the tokens of <c>Docs/ui-ux/tokens/tokens.json</c> and a small selector layer, <c>zauber-components.css</c> the
/// admin's own classes. No <c>!important</c>, and raw values only in the token block; the files load after Radzen's
/// theme and before plugins' stylesheets; the light or dark tokens switch on one attribute set from the theme cookie.
/// </summary>
public class ThemeGuardTests
{
    private const string LayerBanner = "Selector layer, written against";

    [Fact]
    public void Theme_file_has_no_important_and_only_token_values()
    {
        var css = WithoutComments(ReadCss("zauber-theme.css"));
        Assert.DoesNotContain("!important", css, StringComparison.OrdinalIgnoreCase);

        var layer = SelectorLayer(ReadCss("zauber-theme.css"));
        var offences = RawValueOffences(layer).ToList();
        Assert.True(offences.Count == 0,
            "zauber-theme.css's selector layer takes token values only (var(--zauber-*), var(--rz-*)); a value with no " +
            "token is added to Docs/ui-ux/tokens/tokens.json first (guide §5.5):\n" + string.Join("\n", offences));
    }

    [Fact]
    public void Components_file_has_no_important_and_only_token_values()
    {
        var css = ReadCss("zauber-components.css");
        Assert.DoesNotContain("!important", WithoutComments(css), StringComparison.OrdinalIgnoreCase);

        var offences = RawValueOffences(css).ToList();
        Assert.True(offences.Count == 0,
            "zauber-components.css takes token values only (var(--zauber-*), var(--rz-*)):\n" + string.Join("\n", offences));
    }

    [Fact]
    public void Theme_tokens_match_tokens_json()
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(RepositoryRoot(), "Docs", "ui-ux", "tokens", "tokens.json")));
        var tokens = json.RootElement;
        var light = Strings(tokens.GetProperty("light"));
        var dark = Strings(tokens.GetProperty("dark"));
        var ramp = tokens.GetProperty("ramp");
        var radzen = Strings(tokens.GetProperty("radzen"));

        var theme = WithoutComments(ReadCss("zauber-theme.css"));
        var tokenBlock = theme[..theme.IndexOf("@font-face", StringComparison.Ordinal)];
        var blocks = Regex.Matches(tokenBlock, @"(?<selector>:root[^{]*)\{(?<body>[^{}]*)\}").ToList();
        Assert.Equal(4, blocks.Count);
        Assert.Equal(":root", blocks[0].Groups["selector"].Value.Trim());
        Assert.Equal(":root[data-zauber-theme=\"dark\"]", blocks[1].Groups["selector"].Value.Trim());
        Assert.Equal(":root:not([data-zauber-theme=\"light\"])", blocks[2].Groups["selector"].Value.Trim());
        Assert.Equal(":root", blocks[3].Groups["selector"].Value.Trim());

        // The ramp leaves a step the --rz-* map sets (base-200: color-divider) to the map (build_tokens.py)
        var mapped = MappedRampSteps(radzen);
        var expectedLight = light.ToDictionary(t => "--zauber-" + t.Key, t => t.Value);
        foreach (var step in Strings(ramp.GetProperty("light")).Where(s => !mapped.Contains(s.Key)))
        {
            expectedLight["--rz-base-" + step.Key] = step.Value;
        }

        // Dark sets only the tokens whose value differs from light, then its ramp (build_tokens.py)
        var expectedDark = dark.Where(t => light[t.Key] != t.Value).ToDictionary(t => "--zauber-" + t.Key, t => t.Value);
        foreach (var step in Strings(ramp.GetProperty("dark")).Where(s => !mapped.Contains(s.Key)))
        {
            expectedDark["--rz-base-" + step.Key] = step.Value;
        }

        AssertSameDeclarations(expectedLight, Declarations(blocks[0].Groups["body"].Value), "the light tokens");
        AssertSameDeclarations(expectedDark, Declarations(blocks[1].Groups["body"].Value), "the dark tokens");
        AssertSameDeclarations(expectedDark, Declarations(blocks[2].Groups["body"].Value), "the system-dark tokens");
        AssertSameDeclarations(radzen, Declarations(blocks[3].Groups["body"].Value), "the --rz-* map");
    }

    /// <summary>
    /// ZA-666: <c>--rz-base-200</c> is <c>color-divider</c> (guide §4.1), but the dark ramp's step 200 (a light grey,
    /// <c>#D4D4D8</c>) was written under <c>:root[data-zauber-theme="dark"]</c>, which beats the map's <c>:root</c>: in
    /// dark every Radzen hairline and <c>rz-background-color-base-200</c> fill was light grey, and the type editor's
    /// property cards put white text on it (about 1.5:1). A ramp step the map sets is now left to the map in both modes.
    /// </summary>
    [Fact]
    public void ZA666_dark_base_200_is_the_divider_not_the_ramp_s_light_grey()
    {
        var theme = WithoutComments(ReadCss("zauber-theme.css"));
        var tokenBlock = theme[..theme.IndexOf("@font-face", StringComparison.Ordinal)];
        var blocks = Regex.Matches(tokenBlock, @"(?<selector>:root[^{]*)\{(?<body>[^{}]*)\}").ToList();
        var map = Declarations(blocks[3].Groups["body"].Value).ToDictionary(d => d.Property, d => d.Value);

        Assert.Equal("var(--zauber-color-divider)", map["--rz-base-200"]);
        foreach (var block in blocks.Take(3))
        {
            var mode = Declarations(block.Groups["body"].Value).Select(d => d.Property).ToHashSet();
            foreach (var mapped in map.Keys.Where(k => k.StartsWith("--rz-base-", StringComparison.Ordinal)))
            {
                Assert.DoesNotContain(mapped, mode);
            }
        }
    }

    [Fact]
    public void Every_zauber_token_the_theme_files_use_exists()
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(RepositoryRoot(), "Docs", "ui-ux", "tokens", "tokens.json")));
        var names = Strings(json.RootElement.GetProperty("light")).Keys.ToHashSet(StringComparer.Ordinal);
        foreach (var file in new[] { "zauber-theme.css", "zauber-components.css" })
        {
            var unknown = Regex.Matches(WithoutComments(ReadCss(file)), @"var\(--zauber-(?<name>[\w-]+)")
                .Select(m => m.Groups["name"].Value)
                .Where(name => !names.Contains(name))
                .Distinct()
                .ToList();
            Assert.True(unknown.Count == 0, $"{file} uses tokens that are not in tokens.json: {string.Join(", ", unknown)}");
        }
    }

    /// <summary>
    /// ZA-692: an off switch's track was Radzen's --rz-base-200 in light (the divider, #E4E6EB: 1.26:1 on the white
    /// card, its white knob 1.26:1 on it) and base-600 in dark (1.9:1): a switch that is off could not be told from
    /// the card (WCAG 1.4.11). It is a control's boundary, color-border-control (3.45:1 light, 3.67:1 dark; the knob
    /// 3.45:1 and 4.83:1 on it, Docs/ui-ux/contrast.md), as guide §9 says of every control boundary.
    /// </summary>
    [Fact]
    public void ZA692_an_off_switch_s_track_is_a_control_boundary()
    {
        var theme = WithoutComments(ReadCss("zauber-theme.css"));
        Assert.Contains("--rz-switch-background-color: var(--zauber-color-border-control);", theme, StringComparison.Ordinal);

        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(RepositoryRoot(), "Docs", "ui-ux", "tokens", "tokens.json")));
        Assert.Equal("var(--zauber-color-border-control)",
            json.RootElement.GetProperty("radzen").GetProperty("--rz-switch-background-color").GetString());
    }

    /// <summary>A list box of choices (zauber-listbox: allowed views, compositions, the editor settings forms, a
    /// sitemap's types) has the one list box height, a token (M0.9), not a size built from the spacing scale.</summary>
    [Fact]
    public void A_list_box_of_choices_is_the_size_listbox_token_high()
    {
        var listbox = Regex.Match(WithoutComments(ReadCss("zauber-components.css")), @"\.zauber-listbox\s*\{(?<body>[^}]*)\}").Groups["body"].Value;
        Assert.Contains("height: var(--zauber-size-listbox);", listbox, StringComparison.Ordinal);
        Assert.Contains("--zauber-size-listbox: 256px;", ReadCss("zauber-theme.css"), StringComparison.Ordinal);
    }

    [Fact]
    public void The_theme_files_load_in_the_guide_s_order()
    {
        var app = File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS", "Components", "App.razor"));
        AssertInOrder(app, "<RadzenTheme ", "css/zauber-theme.css", "css/zauber-components.css",
            "ZauberCMS.Components.bundle.scp.css", "@foreach (var style in PageStyles)");
        // validation.css is folded into the two files (R1.5) and the Tailwind build is gone (R1.6)
        Assert.DoesNotContain("css/validation.css", app, StringComparison.Ordinal);
        Assert.DoesNotContain("css/admin.css", app, StringComparison.Ordinal);

        var layout = File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Pages", "BlankLayout.razor"));
        AssertInOrder(layout, "<RadzenTheme ", "css/zauber-theme.css", "css/zauber-components.css", "css/account.css");
    }

    [Fact]
    public void The_dark_tokens_switch_on_one_attribute_set_from_the_cookie_and_by_the_toggle()
    {
        var root = RepositoryRoot();
        Assert.Contains(":root[data-zauber-theme=\"dark\"] {", ReadCss("zauber-theme.css"), StringComparison.Ordinal);

        // The same render as RadzenTheme's stylesheet: no light first paint
        var app = File.ReadAllText(Path.Combine(root, "ZauberCMS", "Components", "App.razor"));
        Assert.Contains("<html lang=\"@CurrentLanguage\" data-zauber-theme=\"@TokenMode\">", app, StringComparison.Ordinal);
        Assert.Contains("js/admin-theme.js", app, StringComparison.Ordinal);

        // The toggle: one script call, no reload
        var layout = File.ReadAllText(Path.Combine(root, "ZauberCMS.Components", "Admin", "Layout", "SectionLayout.razor"));
        Assert.Contains("ThemeService.ThemeChanged += OnThemeChanged", layout, StringComparison.Ordinal);
        Assert.Contains("ThemeService.ThemeChanged -= OnThemeChanged", layout, StringComparison.Ordinal);
        Assert.Contains("\"zauberAdminTheme.set\"", layout, StringComparison.Ordinal);
        var script = File.ReadAllText(Path.Combine(root, "ZauberCMS.Components", "wwwroot", "js", "admin-theme.js"));
        Assert.Contains("setAttribute('data-zauber-theme'", script, StringComparison.Ordinal);
    }

    [Fact]
    public void The_font_is_inter_from_radzen_s_own_fonts_folder()
    {
        var theme = ReadCss("zauber-theme.css");
        Assert.Contains("url(\"../../Radzen.Blazor/fonts/InterVariable.woff2\")", theme, StringComparison.Ordinal);
        Assert.Contains("font-family: \"Inter\";", theme, StringComparison.Ordinal);

        // The address is the Radzen package's file
        var props = File.ReadAllText(Path.Combine(RepositoryRoot(), "Directory.Packages.props"));
        var version = Regex.Match(props, @"Include=""Radzen.Blazor""\s+Version=""(?<v>[^""]+)""").Groups["v"].Value;
        var packages = Environment.GetEnvironmentVariable("NUGET_PACKAGES") is { Length: > 0 } folder
            ? folder
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
        Assert.True(File.Exists(Path.Combine(packages, "radzen.blazor", version, "staticwebassets", "fonts", "InterVariable.woff2")),
            "Radzen.Blazor no longer ships fonts/InterVariable.woff2");
    }

    // ---- The rule can fail ----

    [Fact]
    public void The_token_value_rule_finds_raw_lengths_and_colours_but_not_tokens()
    {
        const string css = """
                           .a { padding: 0 0.875rem; gap: var(--zauber-space-2); width: 100%; }
                           .b { color: #fff; box-shadow: inset 1px 0 0 rgba(255,255,255,0.28); transform: rotate(90deg); }
                           .c { border: var(--rz-border-width) solid white; margin: calc(var(--zauber-space-1) * -1); z-index: var(--zauber-z-raised); }
                           @media (max-width: 768px) { .d { height: 44px; letter-spacing: -0.015em; } }
                           .e { letter-spacing: 1.25px; }
                           """;
        Assert.Equal(["padding: 0 0.875rem", "color: #fff", "box-shadow: inset 1px 0 0 rgba(255,255,255,0.28)",
                "border: var(--rz-border-width) solid white", "height: 44px", "letter-spacing: 1.25px"],
            RawValueOffences(css));
    }

    // ---- Helpers ----

    private static readonly Regex Length =
        new(@"(?<![\w-])-?\d*\.?\d+(px|rem|em|pt|pc|cm|mm|in|vh|vw|vmin|vmax|ch|ex)\b", RegexOptions.Compiled);

    private static readonly Regex Hex = new(@"#[0-9a-fA-F]{3,8}\b", RegexOptions.Compiled);

    private static readonly Regex ColourFunction =
        new(@"\b(rgba?|hsla?|hwb|lab|lch|oklab|oklch|color)\(", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // A colour by name: the common ones (transparent and currentColor follow the theme and are allowed)
    private static readonly Regex NamedColour =
        new(@"(?<![\w#-])(white|black|red|green|blue|gray|grey|silver|yellow|orange|purple|pink)(?![\w-])", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // Tracking in em is the type role's own (type-display -0.015em, type-caption +0.01em in tokens.md): relative to the size
    private static readonly Regex Tracking = new(@"^-?\d*\.?\d+em$", RegexOptions.Compiled);

    /// <summary>Each declaration with a raw length or colour, as "property: value" (the @font-face block is the font's).</summary>
    internal static IEnumerable<string> RawValueOffences(string css)
    {
        var text = Regex.Replace(WithoutComments(css), @"@font-face\s*\{[^}]*\}", "");
        foreach (Match block in Regex.Matches(text, @"\{(?<body>[^{}]*)\}"))
        {
            foreach (var (property, value) in Declarations(block.Groups["body"].Value))
            {
                var rawLength = Length.IsMatch(value) && !(property == "letter-spacing" && Tracking.IsMatch(value));
                if (rawLength || Hex.IsMatch(value) || ColourFunction.IsMatch(value) || NamedColour.IsMatch(value))
                {
                    yield return $"{property}: {value}";
                }
            }
        }
    }

    private static List<(string Property, string Value)> Declarations(string body) =>
        body.Split(';')
            .Select(part => part.Split(':', 2))
            .Where(parts => parts.Length == 2 && parts[0].Trim().Length > 0)
            .Select(parts => (parts[0].Trim(), Regex.Replace(parts[1].Trim(), @"\s+", " ")))
            .ToList();

    private static void AssertSameDeclarations(Dictionary<string, string> expected, List<(string Property, string Value)> actual, string what)
    {
        var declared = actual.ToDictionary(d => d.Property, d => d.Value, StringComparer.Ordinal);
        Assert.True(declared.Count == actual.Count, $"zauber-theme.css declares a name twice in {what}");
        var missing = expected.Where(e => !declared.TryGetValue(e.Key, out var value) || value != e.Value)
            .Select(e => $"{e.Key}: {e.Value}").ToList();
        var extra = declared.Keys.Where(name => !expected.ContainsKey(name)).ToList();
        Assert.True(missing.Count == 0 && extra.Count == 0,
            $"zauber-theme.css's {what} differ from Docs/ui-ux/tokens/tokens.json: run build_tokens.py and copy the block " +
            $"from Docs/ui-ux/tokens/overrides.css.\nExpected, not found: {string.Join("; ", missing)}\nNot in tokens.json: {string.Join("; ", extra)}");
    }

    private static HashSet<string> MappedRampSteps(Dictionary<string, string> radzen) =>
        radzen.Keys.Where(k => k.StartsWith("--rz-base-", StringComparison.Ordinal)).Select(k => k["--rz-base-".Length..]).ToHashSet();

    private static Dictionary<string, string> Strings(JsonElement element) =>
        element.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString() ?? "", StringComparer.Ordinal);

    private static void AssertInOrder(string text, params string[] parts)
    {
        var at = -1;
        foreach (var part in parts)
        {
            var next = text.IndexOf(part, StringComparison.Ordinal);
            Assert.True(next >= 0, $"Not found: {part}");
            Assert.True(next > at, $"Out of order: {part} (UI-UX guide §5.2)");
            at = next;
        }
    }

    private static string SelectorLayer(string css)
    {
        var banner = css.IndexOf(LayerBanner, StringComparison.Ordinal);
        Assert.True(banner > 0, "zauber-theme.css has no selector-layer banner");
        // From the banner's own comment, so the comment is stripped whole
        return css[css.LastIndexOf("/*", banner, StringComparison.Ordinal)..];
    }

    private static string WithoutComments(string css) => Regex.Replace(css, @"/\*.*?\*/", " ", RegexOptions.Singleline);

    private static string ReadCss(string file) =>
        File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "wwwroot", "css", file));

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
