using System.Globalization;
using System.Text.RegularExpressions;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The UI redesign's design-system guard, baseline stage (Roadmap R0.3; Docs/ui-ux/UI-UX-GUIDE.md §2 rule 6, §6.1,
/// §14.2). It counts, per admin file, what the redesign removes:
/// <list type="bullet">
/// <item><c>inline-style</c>: a <c>style</c>/<c>Style</c> attribute (and a render builder's <c>"style"</c> attribute);</item>
/// <item><c>tailwind-spacing</c>, <c>tailwind-colour</c>: Tailwind's padding, margin, gap and space utilities, and its
/// palette colours, in a class attribute; <c>tailwind-other</c>: any other utility the Tailwind build
/// (<c>wwwroot/css/admin.css</c>) makes;</item>
/// <item><c>important</c>: <c>!important</c>;</item>
/// <item><c>hex-colour</c>: a raw hex colour (also as a <c>var()</c> fallback);</item>
/// <item><c>off-vocabulary-button</c>: a <c>RadzenButton</c> outside the button vocabulary (guide §6.1).</item>
/// </list>
/// The counts are held in <c>DesignSystemBaseline.txt</c>, which may only shrink: a file may not go over its count
/// (<see cref="Violations_never_exceed_baseline"/>), and a count the tree has gone under must be lowered
/// (<see cref="The_baseline_has_no_slack"/>). Admin files are the admin UI, the account pages and the installer
/// (guide §1), not the front-end. R1.7 folds this into <see cref="TypographyGuardTests"/> with an empty list.
/// </summary>
public class DesignSystemGuardTests
{
    private const string BaselinePath = "tests/ZauberCMS.Components.Tests/Admin/DesignSystemBaseline.txt";

    /// <summary>Set it to a file's path to have the counts found written there, in the baseline's format.</summary>
    private const string WriteActualVariable = "ZAUBER_DESIGN_SYSTEM_ACTUAL";

    internal const string InlineStyle = "inline-style";
    internal const string TailwindSpacing = "tailwind-spacing";
    internal const string TailwindColour = "tailwind-colour";
    internal const string TailwindOther = "tailwind-other";
    internal const string Important = "important";
    internal const string HexColour = "hex-colour";
    internal const string OffVocabularyButton = "off-vocabulary-button";

    private const string Components = "ZauberCMS.Components";

    // The admin's folders in ZauberCMS.Components (every file kind), as the typography guard scopes them, with the
    // account pages, and the site fallback pages and block preview fallback that share the admin's look
    private static readonly string[] AdminFolders =
        ["Admin", "Editors", "Seo", "Shared", "ContextMenus", "Trees", "Modal", "Account", "Core"];

    private static readonly string[] AdminFiles =
    [
        Components + "/Pages/BlankLayout.razor", Components + "/Pages/NotFound404.razor",
        Components + "/Pages/MissingView.razor", Components + "/Pages/NewSite.razor",
        Components + "/ContentComponents/ContentBlockPreviewFallback.razor",
        // The admin's own stylesheets (admin.css is Tailwind's output: its source is input.css). zauber-theme.css is
        // read without its token block (ThemeTokenBlock); admin-type.css was folded into it and zauber-components.css (R1.3)
        ThemeFile, Components + "/wwwroot/css/zauber-components.css", Components + "/wwwroot/css/account.css",
        Components + "/wwwroot/css/validation.css", Components + "/Tailwind/input.css",
        // The admin's head (App.razor) and router
        "ZauberCMS/Components/App.razor", "ZauberCMS/Components/Routes.razor"
    ];

    // The theme: its token block is where the raw values belong (guide §4, §5.4), so only its selector layer counts
    private const string ThemeFile = Components + "/wwwroot/css/zauber-theme.css";

    // The installer's pages and their inline stylesheet
    private const string InstallerFolder = "ZauberCMS.Core/Installer/Components";

    // A site's own front-end helper that lives in Shared (Bootstrap's pagination)
    private static readonly string[] FrontEndFiles = [Components + "/Shared/BootstrapPagination.razor"];

    // ---- The guard ----

    [Fact]
    public void Violations_never_exceed_baseline()
    {
        var actual = Count(ScannedFiles());
        WriteActualWhenAsked(actual);
        var over = OverBaseline(actual, Baseline());
        Assert.True(over.Count == 0,
            "These admin files have more design-system violations than DesignSystemBaseline.txt allows " +
            "(Docs/ui-ux/UI-UX-GUIDE.md §2 rule 6, §6.1): use the tokens and the selector layer, not inline styles, " +
            "Tailwind, !important or hex colours, and a button from the vocabulary. The list may only shrink.\n" +
            string.Join("\n", over));
    }

    [Fact]
    public void The_baseline_has_no_slack()
    {
        var actual = Count(ScannedFiles());
        var slack = Baseline()
            .Where(entry => actual.GetValueOrDefault(entry.Key) < entry.Value)
            .Select(entry => $"{entry.Key.Path}\t{entry.Key.Kind}\t{entry.Value} -> {actual.GetValueOrDefault(entry.Key)}")
            .Order(StringComparer.Ordinal)
            .ToList();
        Assert.True(slack.Count == 0,
            "Fewer violations than DesignSystemBaseline.txt lists: lower these counts (remove a line at 0), so they " +
            $"cannot come back. {WriteActualVariable}=<file> writes the current counts.\n" + string.Join("\n", slack));
    }

    [Fact]
    public void Adding_one_inline_style_exceeds_the_baseline()
    {
        // A real admin file at its baseline count, with one more inline style
        var baseline = Baseline();
        var files = ScannedFiles().ToList();
        var (path, text, kind) = files.First(f => f.Kind == FileKind.Razor && !baseline.ContainsKey((f.Path, InlineStyle)));
        var changed = files.Where(f => f.Path != path)
            .Append((path, text + "\n<div style=\"margin: 0\"></div>\n", kind));

        var over = OverBaseline(Count(changed), baseline);

        Assert.Contains($"{path}\t{InlineStyle}\t1 (baseline 0)", over);
    }

    // ---- Each counter finds what it is for and passes what it allows ----

    [Fact]
    public void The_theme_s_token_block_is_not_counted_but_its_selector_layer_is()
    {
        const string theme = """
                             /* zauber-theme.css */
                             :root { --zauber-color-canvas: #F4F5F7; --rz-on-danger: #FFFFFF; }
                             /* ====
                                Selector layer, written against Radzen.Blazor 13.4.0
                                ==== */
                             .rz-button { color: #fff !important; }
                             """;
        var counts = Counts(WithoutTokenBlock(theme), FileKind.Css);
        Assert.Equal(1, counts[HexColour]);
        Assert.Equal(1, counts[Important]);
        Assert.Equal(0, Counts(WithoutTokenBlock(File.ReadAllText(Path.Combine(RepositoryRoot(), ThemeFile))), FileKind.Css)[HexColour]);
    }

    [Fact]
    public void The_inline_style_counter_finds_style_attributes_and_builder_styles()
    {
        const string markup = """
                              <RadzenStack Style="gap: 4px" /><div style="@($"width: {w}px")"></div>
                              <div class="a" data-style="x"></div> @* <div style="in a comment"></div> *@
                              """;
        Assert.Equal(2, Counts(markup, FileKind.Razor)[InlineStyle]);
        Assert.Equal(1, Counts("""builder.AddAttribute(4, "style", "opacity: 0.6");""", FileKind.CSharp)[InlineStyle]);
    }

    [Fact]
    public void The_tailwind_counters_split_spacing_colour_and_the_rest()
    {
        var defined = new HashSet<string>(StringComparer.Ordinal) { "flex", "items-center", "w-full", "grid-cols-2" };
        const string markup = """
                              <div class="flex items-center p-2 mb-4 -mt-1 gap-x-2 space-y-2 text-slate-500 bg-white rz-p-2 zauber-row">
                              <RadzenStack Class="@(_open ? "w-full p-[3px]" : "sm:grid-cols-2") hover:bg-red-50/50 md:px-4" />
                              """;
        var counts = Counts(markup, FileKind.Razor, defined);
        Assert.Equal(7, counts[TailwindSpacing]); // p-2 mb-4 -mt-1 gap-x-2 space-y-2 p-[3px] md:px-4
        Assert.Equal(3, counts[TailwindColour]);  // text-slate-500 bg-white hover:bg-red-50/50
        Assert.Equal(4, counts[TailwindOther]);   // flex items-center w-full sm:grid-cols-2
    }

    [Fact]
    public void The_important_and_hex_counters_read_css_and_markup()
    {
        const string css = """
                           /* #fff !important in a comment */
                           .a { color: #FFF !important; border: 1px solid var(--rz-base-300, #e0e0e0); }
                           #db-string:checked + .x { display: none ! important; }
                           """;
        var counts = Counts(css, FileKind.Css);
        Assert.Equal(2, counts[Important]);
        Assert.Equal(2, counts[HexColour]);

        const string markup = """
                              <a href="#main">x</a><RadzenColorPicker Value="#336699" />
                              <div style="color: #333"></div><style>.b { background: #abcdef; }</style>
                              """;
        Assert.Equal(3, Counts(markup, FileKind.Razor)[HexColour]);
    }

    [Fact]
    public void The_button_counter_knows_the_vocabulary()
    {
        const string markup = """
                              <RadzenButton Text="Create" />
                              <RadzenButton ButtonStyle="ButtonStyle.Base" Variant="Variant.Outlined" Size="ButtonSize.Small" />
                              <RadzenButton ButtonStyle="ButtonStyle.Base" Variant="Variant.Text" Icon="close" />
                              <RadzenButton ButtonStyle="ButtonStyle.Danger" Variant="Variant.Flat" Shade="Shade.Lighter" />
                              <RadzenButton ButtonStyle="ButtonStyle.Success" Text="Save and publish" />
                              <RadzenButton ButtonStyle="@ButtonStyle" Variant="@Variant" />
                              <RadzenButton ButtonStyle="ButtonStyle.Light" />
                              <RadzenButton Size="ButtonSize.ExtraSmall" />
                              <RadzenButton ButtonStyle="ButtonStyle.Primary" Variant="Variant.Outlined" />
                              <RadzenButton ButtonStyle="@(_x ? ButtonStyle.Base : ButtonStyle.Dark)" Variant="Variant.Text" />
                              <RadzenButtonGroup />
                              """;
        Assert.Equal(4, Counts(markup, FileKind.Razor)[OffVocabularyButton]);
    }

    // ---- The count ----

    internal enum FileKind { Razor, Css, CSharp }

    private static Dictionary<(string Path, string Kind), int> Count(IEnumerable<(string Path, string Text, FileKind Kind)> files)
    {
        var tailwind = TailwindUtilities();
        var counts = new Dictionary<(string, string), int>();
        foreach (var (path, text, kind) in files)
        {
            foreach (var (rule, count) in Counts(text, kind, tailwind).Where(c => c.Value > 0))
            {
                counts[(path, rule)] = count;
            }
        }

        return counts;
    }

    internal static Dictionary<string, int> Counts(string text, FileKind kind, HashSet<string>? tailwind = null)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            [InlineStyle] = 0, [TailwindSpacing] = 0, [TailwindColour] = 0, [TailwindOther] = 0,
            [Important] = 0, [HexColour] = 0, [OffVocabularyButton] = 0
        };

        if (kind == FileKind.Css)
        {
            var css = WithoutCssComments(text);
            counts[Important] = ImportantRule.Count(css);
            counts[HexColour] = Hex.Count(css);
            return counts;
        }

        if (kind == FileKind.CSharp)
        {
            // The installer's inline stylesheet and render builders' attributes are C# strings
            counts[InlineStyle] = BuilderStyle.Count(text);
            counts[Important] = ImportantRule.Count(text);
            counts[HexColour] = Hex.Count(text);
            return counts;
        }

        var razor = WithoutRazorComments(text);
        counts[InlineStyle] = StyleAttribute.Count(razor) + BuilderStyle.Count(razor);
        counts[Important] = ImportantRule.Count(razor);

        // Hex: in a style attribute or a <style> block, or a quoted colour value (Value="#336699")
        var styles = AttributeValues(razor, StyleAttribute).Concat(StyleBlock.Matches(razor).Select(m => m.Groups["css"].Value));
        counts[HexColour] = styles.Sum(s => Hex.Count(WithoutCssComments(s))) + QuotedHex.Count(razor);

        foreach (var token in AttributeValues(razor, ClassAttribute).SelectMany(ClassTokens))
        {
            var utility = WithoutVariants(token);
            if (Spacing.IsMatch(utility))
            {
                counts[TailwindSpacing]++;
            }
            else if (Colour.IsMatch(utility))
            {
                counts[TailwindColour]++;
            }
            else if (tailwind != null && tailwind.Contains(utility))
            {
                counts[TailwindOther]++;
            }
        }

        counts[OffVocabularyButton] = RadzenButtonTag.Matches(razor).Count(m => !InVocabulary(m.Value));
        return counts;
    }

    private static readonly Regex StyleAttribute = new(@"(?<![\w@.-])(style|Style)\s*=\s*""", RegexOptions.Compiled);
    private static readonly Regex BuilderStyle = new(@"AddAttribute\(\s*\d+\s*,\s*""(style|Style)""", RegexOptions.Compiled);
    private static readonly Regex ClassAttribute = new(@"(?<![\w@.-])(class|Class)\s*=\s*""", RegexOptions.Compiled);
    private static readonly Regex StyleBlock = new(@"<style[^>]*>(?<css>.*?)</style>", RegexOptions.Compiled | RegexOptions.Singleline);
    private static readonly Regex ImportantRule = new(@"!\s*important\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex Hex = new(@"#[0-9a-fA-F]{3,8}(?![\w-])", RegexOptions.Compiled);
    private static readonly Regex QuotedHex = new(@"""#[0-9a-fA-F]{3,8}""", RegexOptions.Compiled);

    private const string Palette =
        "slate|gray|zinc|neutral|stone|red|orange|amber|yellow|lime|green|emerald|teal|cyan|sky|blue|indigo|violet|purple|fuchsia|pink|rose";

    private static readonly Regex Spacing = new(
        @"^-?(p|px|py|pt|pr|pb|pl|ps|pe|m|mx|my|mt|mr|mb|ml|ms|me|gap|gap-x|gap-y|space-x|space-y)-(\d+(\.\d+)?|px|auto|reverse|\[[^\]]+\])$",
        RegexOptions.Compiled);

    private static readonly Regex Colour = new(
        @"^(text|bg|border(-[trblxyse])?|ring|ring-offset|divide|fill|stroke|outline|decoration|placeholder|from|via|to|accent|caret|shadow)-" +
        @"((" + Palette + @")-(50|[1-9]00|950)|white|black|transparent|current|inherit|\[(#|rgba?\(|hsla?\()[^\]]*\])(/\d+)?$",
        RegexOptions.Compiled);

    // "hover:", "sm:", "[&>*]:" and the important "!" before a utility
    private static string WithoutVariants(string token)
    {
        var depth = 0;
        var start = 0;
        for (var i = 0; i < token.Length; i++)
        {
            switch (token[i])
            {
                case '[': depth++; break;
                case ']': depth--; break;
                case ':' when depth == 0: start = i + 1; break;
            }
        }

        return token[start..].TrimStart('!');
    }

    // A class attribute's names: those written out, and those in a Razor expression's string literals
    private static IEnumerable<string> ClassTokens(string value)
    {
        var literals = Regex.Matches(value, @"""(?<s>[^""]*)""").Select(m => m.Groups["s"].Value);
        var written = Regex.Replace(value, @"@\((?:[^()]|\((?:[^()]|\([^()]*\))*\))*\)|@[\w.]+(\([^)]*\))?", " ");
        return literals.Append(written)
            .SelectMany(part => part.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .Where(token => Regex.IsMatch(token, @"^!?-?[A-Za-z\[][\w:/.\[\]%&>*#(),-]*$"));
    }

    // ---- Buttons (guide §6.1): primary, publish, secondary, tertiary, danger; md and sm ----

    private static readonly Regex RadzenButtonTag = new(@"<RadzenButton(?=[\s/>])(?:[^>""]|""[^""]*"")*>", RegexOptions.Compiled);

    private static readonly HashSet<string> Vocabulary = new(StringComparer.Ordinal)
    {
        "Primary/Filled/Default",   // primary
        "Success/Filled/Default",   // publish (Save and publish only)
        "Base/Outlined/Default",    // secondary
        "Base/Text/Default",        // tertiary
        "Danger/Filled/Default",    // danger in a confirm
        "Danger/Flat/Lighter"       // danger in a page header or toolbar
    };

    private static bool InVocabulary(string tag)
    {
        var styles = EnumValues(tag, "ButtonStyle", "ButtonStyle", "Primary");
        var variants = EnumValues(tag, "Variant", "Variant", "Filled");
        var shades = EnumValues(tag, "Shade", "Shade", "Default");
        var sizes = EnumValues(tag, "Size", "ButtonSize", "Medium");
        if (styles == null || variants == null || shades == null || sizes == null)
        {
            return true; // set from a parameter: this file cannot tell
        }

        return !sizes.Any(size => size is "ExtraSmall" or "Large") &&
               styles.All(style => variants.All(variant => shades.All(shade => Vocabulary.Contains($"{style}/{variant}/{shade}"))));
    }

    // The enum values an attribute names (several in a conditional); its default when absent; null when it names none
    private static List<string>? EnumValues(string tag, string attribute, string enumName, string defaultValue)
    {
        var match = Regex.Match(tag, $@"(?<![\w-]){attribute}\s*=\s*""(?<v>[^""]*)""");
        if (!match.Success)
        {
            return [defaultValue];
        }

        var values = Regex.Matches(match.Groups["v"].Value, $@"\b{enumName}\.(?<e>\w+)").Select(m => m.Groups["e"].Value).ToList();
        return values.Count > 0 ? values : null;
    }

    // ---- The files ----

    private static IEnumerable<(string Path, string Text, FileKind Kind)> ScannedFiles()
    {
        var root = RepositoryRoot();
        var paths = AdminFolders
            .SelectMany(folder => SourceFiles(Path.Combine(root, Components, folder)))
            .Concat(SourceFiles(Path.Combine(root, InstallerFolder)))
            .Select(file => Relative(root, file))
            .Concat(AdminFiles)
            .Concat(AdminFiles.Where(f => f.EndsWith(".razor", StringComparison.Ordinal)).Select(f => f + ".css")
                .Where(f => File.Exists(Path.Combine(root, f))))
            .Where(path => !FrontEndFiles.Contains(path))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);

        foreach (var path in paths)
        {
            var kind = path.EndsWith(".css", StringComparison.Ordinal) ? FileKind.Css
                : path.EndsWith(".cs", StringComparison.Ordinal) ? FileKind.CSharp
                : FileKind.Razor;
            var text = File.ReadAllText(Path.Combine(root, path));
            yield return (path, path == ThemeFile ? WithoutTokenBlock(text) : text, kind);
        }
    }

    /// <summary>
    /// zauber-theme.css from its selector layer on: the token block before it (the generated --zauber-* and --rz-*
    /// values, Docs/ui-ux/tokens/overrides.css) is the one place raw values belong (guide §5.4). ThemeGuardTests checks
    /// that block against tokens.json and keeps the layer to token values.
    /// </summary>
    internal static string WithoutTokenBlock(string theme)
    {
        var banner = theme.IndexOf("Selector layer, written against", StringComparison.Ordinal);
        if (banner < 0)
        {
            throw new InvalidOperationException("zauber-theme.css has no selector-layer banner: the guard cannot tell its token block");
        }

        return theme[theme.LastIndexOf("/*", banner, StringComparison.Ordinal)..];
    }

    private static IEnumerable<string> SourceFiles(string folder) =>
        Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".razor", StringComparison.Ordinal) || f.EndsWith(".css", StringComparison.Ordinal) ||
                        f.EndsWith(".cs", StringComparison.Ordinal))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal) &&
                        !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    /// <summary>The utilities Tailwind compiled into admin.css: its class names, less those input.css writes itself.</summary>
    private static HashSet<string> TailwindUtilities()
    {
        var root = RepositoryRoot();
        var compiled = CssClasses(File.ReadAllText(Path.Combine(root, Components, "wwwroot", "css", "admin.css")));
        compiled.ExceptWith(CssClasses(File.ReadAllText(Path.Combine(root, Components, "Tailwind", "input.css"))));
        return compiled;
    }

    private static HashSet<string> CssClasses(string css) =>
        Regex.Matches(WithoutCssComments(css), @"\.((?:[A-Za-z0-9_-]|\\.)+)")
            .Select(m => Regex.Replace(m.Groups[1].Value, @"\\(.)", "$1"))
            .Select(WithoutVariants)
            .ToHashSet(StringComparer.Ordinal);

    private static IEnumerable<string> AttributeValues(string text, Regex attribute)
    {
        foreach (Match match in attribute.Matches(text))
        {
            var start = match.Index + match.Length;
            var depth = 0;
            var end = start;
            for (; end < text.Length; end++)
            {
                var c = text[end];
                if (c == '(')
                {
                    depth++;
                }
                else if (c == ')')
                {
                    depth--;
                }
                else if (c == '"' && depth <= 0)
                {
                    break;
                }
            }

            yield return text[start..end];
        }
    }

    private static string WithoutRazorComments(string text) =>
        Regex.Replace(text, @"@\*.*?\*@|<!--.*?-->", "", RegexOptions.Singleline);

    private static string WithoutCssComments(string css) => Regex.Replace(css, @"/\*.*?\*/", "", RegexOptions.Singleline);

    // ---- The baseline ----

    private static Dictionary<(string Path, string Kind), int> Baseline() =>
        File.ReadAllLines(Path.Combine(RepositoryRoot(), BaselinePath))
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith('#'))
            .Select(line => line.Split('\t'))
            .ToDictionary(parts => (parts[0], parts[1]), parts => int.Parse(parts[2], CultureInfo.InvariantCulture));

    private static List<string> OverBaseline(Dictionary<(string Path, string Kind), int> actual,
        Dictionary<(string Path, string Kind), int> baseline) =>
        actual
            .Where(entry => entry.Value > baseline.GetValueOrDefault(entry.Key))
            .Select(entry => $"{entry.Key.Path}\t{entry.Key.Kind}\t{entry.Value} (baseline {baseline.GetValueOrDefault(entry.Key)})")
            .Order(StringComparer.Ordinal)
            .ToList();

    private static void WriteActualWhenAsked(Dictionary<(string Path, string Kind), int> actual)
    {
        if (Environment.GetEnvironmentVariable(WriteActualVariable) is { Length: > 0 } target)
        {
            File.WriteAllLines(target, actual
                .Select(entry => $"{entry.Key.Path}\t{entry.Key.Kind}\t{entry.Value.ToString(CultureInfo.InvariantCulture)}")
                .Order(StringComparer.Ordinal));
        }
    }

    private static string Relative(string root, string file) => Path.GetRelativePath(root, file).Replace('\\', '/');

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
