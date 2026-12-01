using System.Text;
using System.Text.RegularExpressions;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// Roadmap D366 (Phase 10ui, the owner's "consistent fonts and UI through everything"): the admin keeps one type scale
/// and the theme's colours (Docs/AdminUI.md "Typography and page layout"). Six rules a source scan can check, over
/// the admin's .razor and .razor.css files (the account pages for the rules that fit them):
/// <list type="number">
/// <item>no inline font style (<c>style="font-size: …"</c>): the type roles (zauber-components.css) are the sizes;</item>
/// <item>no raw <c>&lt;h1&gt;</c>–<c>&lt;h6&gt;</c>: <c>AdminHeading</c>, <c>AdminPageHeader</c> and <c>AdminBox</c> give the tag and its look apart;</item>
/// <item>no Radzen <c>TextStyle.H*</c> or <c>DisplayH*</c>: Material's display sizes, which follow the window's width;</item>
/// <item>no Tailwind type or colour utility (<c>text-sm</c>, <c>font-bold</c>, <c>text-gray-500</c>);</item>
/// <item>no hard-coded colour (<c>#e3e3e3</c>, <c>rgb(…)</c>, <c>dimgray</c>) but a <c>var(--…, fallback)</c>'s: they break the dark theme;</item>
/// <item>no class that nothing defines (Bootstrap's <c>text-muted</c>, an invented <c>rz-text-success</c>).</item>
/// </list>
/// Phase 10ui-3 (Roadmap D406) makes the guard strict: <c>TypographyKnownOffenders.txt</c> stays empty (comments
/// only), and any offence fails. (It read Tailwind's source too, while the admin loaded its build: ZA-525, ZA-534;
/// R1.6 removed both.)
/// UI redesign R1.3 (Roadmap D507): the sizes are the seven type tokens of <c>zauber-theme.css</c>; no stylesheet of
/// ZauberCMS's sets a font size, a font or a line height outside them (<see cref="No_font_size_outside_type_tokens"/>).
/// </summary>
public partial class TypographyGuardTests
{
    private const string ComponentsFolder = "ZauberCMS.Components";
    private const string KnownOffendersPath = "tests/ZauberCMS.Components.Tests/Admin/TypographyKnownOffenders.txt";

    /// <summary>Set it to a file's path to have the offences found written there (sorted, in the list's format).</summary>
    private const string WriteActualVariable = "ZAUBER_TYPOGRAPHY_ACTUAL";

    // The admin's folders: every rule
    private static readonly string[] AdminFolders = ["Admin", "Editors", "Seo", "Shared", "ContextMenus", "Trees", "Modal"];

    // The account pages and the site's fallback pages in the account layout (BlankLayout): no inline type, no
    // Tailwind type or colour, no hard-coded colour, only classes that exist (account.css, zauber-components.css, Radzen's)
    private static readonly string[] AccountPaths =
        ["Account", "Pages/BlankLayout.razor", "Pages/NotFound404.razor", "Pages/MissingView.razor", "Pages/NewSite.razor"];

    // What the admin does not load (App.razor): a class only these define does nothing on an admin page
    private static readonly string[] AccountOnlySheets = ["account.css"];

    // A site's own front-end helpers that live in Shared: their markup is the site's (Bootstrap's pagination)
    private static readonly string[] FrontEndFiles = [ComponentsFolder + "/Shared/BootstrapPagination.razor"];

    // Where a raw heading belongs: the side panel's title is its dialog's own h2 (Roadmap D362)
    private static readonly string[] RawHeadingAllowed = [ComponentsFolder + "/Modal/BlazoredModalInstance.razor"];

    // Classes with no style of their own that name a component or a part of it on purpose: the hooks a site's
    // stylesheet, a script or a test reaches it by. Not dead names: keep the list short
    private static readonly HashSet<string> HookClasses = new(StringComparer.Ordinal)
    {
        "zauber-item-chooser", "zauber-item-chooser-icon", "zauber-item-chooser-name", // ItemChooser (its tests read the names)
        "zauber-cropper",           // the Image Cropper's root (ImageCropperProperty.razor.css styles its parts)
        "zauber-error-boundary",    // AdminErrorBoundary's message
        "block-list-item",          // a Block List row (BlockListItem.razor.css styles its parts)
        "block-preview",            // a block's preview host (block-preview.js)
        "blazored-modal-focus-trap" // the vendored modal's focus trap
    };

    internal const string InlineFont = "inline-font";
    internal const string RawHeading = "raw-heading";
    internal const string DisplayTextStyle = "display-text-style";
    internal const string TailwindTypeOrColour = "tailwind-type-colour";
    internal const string HardCodedColour = "hard-coded-colour";
    internal const string UnknownClass = "unknown-class";

    [Fact]
    public void There_is_no_typography_offence()
    {
        var actual = Offences().ToList();
        WriteActualWhenAsked(actual);
        Assert.True(actual.Count == 0,
            "These break the admin's type scale or theme (Docs/AdminUI.md \"Typography and page layout\"): use " +
            "AdminPageHeader, AdminBox, AdminHeading, AdminFooterActions, PropertyInfo and the zauber-* classes of " +
            "zauber-components.css, the theme's tokens, and only classes that exist. Do not list them in " +
            "TypographyKnownOffenders.txt: that file stays empty (Roadmap D406).\n" +
            string.Join("\n", actual.Select(o => $"{o.Key}    ({o.Path}:{o.Line})").Distinct()));
    }

    [Fact]
    public void The_known_offenders_list_is_empty()
    {
        var lines = KnownOffenders();
        Assert.True(lines.Count == 0,
            "TypographyKnownOffenders.txt must stay empty so a new offence fails (Roadmap D406). Delete:\n" +
            string.Join("\n", lines));
    }

    [Fact]
    public void App_links_the_theme_files_and_the_account_layout_loads_nothing_from_a_cdn()
    {
        var root = RepositoryRoot();
        var app = File.ReadAllText(Path.Combine(root, "ZauberCMS", "Components", "App.razor"));
        Assert.Contains("Assets[\"_content/ZauberCMS.Components/css/zauber-theme.css\"]", app, StringComparison.Ordinal);
        Assert.Contains("Assets[\"_content/ZauberCMS.Components/css/zauber-components.css\"]", app, StringComparison.Ordinal);
        // admin-type.css is folded into the tokens and zauber-components.css (R1.3, D507)
        Assert.DoesNotContain("admin-type.css", app, StringComparison.Ordinal);

        var layout = File.ReadAllText(Path.Combine(root, ComponentsFolder, "Pages", "BlankLayout.razor"));
        Assert.DoesNotMatch(new Regex(@"(href|src)\s*=\s*""(https?:)?//", RegexOptions.IgnoreCase), layout);
        Assert.DoesNotContain("bootstrap.min.css", layout, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Assets[\"_content/ZauberCMS.Components/css/zauber-theme.css\"]", layout, StringComparison.Ordinal);
        Assert.Contains("Assets[\"_content/ZauberCMS.Components/css/zauber-components.css\"]", layout, StringComparison.Ordinal);
        Assert.Contains("Assets[\"_content/ZauberCMS.Components/css/account.css\"]", layout, StringComparison.Ordinal);
        Assert.DoesNotContain("admin-type.css", layout, StringComparison.Ordinal);
        Assert.Contains("<RadzenTheme Theme=\"@ThemeName\"/>", layout, StringComparison.Ordinal);
        // The page scrolls when it is taller than the window (ZA-517): the layout held it at 100vh with overflow hidden
        Assert.DoesNotContain("overflow: hidden", layout, StringComparison.Ordinal);
        var account = File.ReadAllText(Path.Combine(root, ComponentsFolder, "wwwroot", "css", "account.css"));
        Assert.Contains("min-height: 100vh", account, StringComparison.Ordinal);

        foreach (var sheet in new[] { "zauber-theme.css", "zauber-components.css", "account.css" })
        {
            Assert.True(File.Exists(Path.Combine(root, ComponentsFolder, "wwwroot", "css", sheet)), sheet + " is missing");
        }

        Assert.False(File.Exists(Path.Combine(root, ComponentsFolder, "wwwroot", "css", "admin-type.css")),
            "admin-type.css is folded into zauber-theme.css and zauber-components.css (R1.3)");
    }

    /// <summary>
    /// UI redesign R1.3 (Roadmap D507): the seven type tokens are the only sizes. A stylesheet of ZauberCMS's (the
    /// admin's and the account pages': wwwroot/css, every .razor.css, a .razor's &lt;style&gt;) sets <c>font</c> only
    /// from a <c>var(--zauber-type-*)</c>, <c>font-size</c> only from a <c>var(--zauber-*)</c> token (an icon's glyph:
    /// <c>size-icon</c>, <c>size-icon-sm</c>), a component's <c>var(--zc-*, var(--zauber-*))</c> or <c>inherit</c>, and no
    /// <c>line-height</c> in a length. The token block itself (custom properties) is where the sizes are.
    /// </summary>
    [Fact]
    public void No_font_size_outside_type_tokens()
    {
        var offences = FontSizeSheets().SelectMany(sheet => FontSizeOffences(sheet.Css).Select(o => $"{sheet.Path}: {o}")).ToList();
        Assert.True(offences.Count == 0,
            "Use a type role (zauber-components.css: zauber-page-title, zauber-label, zauber-help …) or " +
            "font: var(--zauber-type-…) var(--zauber-font-sans); an icon's size is var(--zauber-size-icon) or " +
            "var(--zauber-size-icon-sm) (Docs/AdminUI.md \"Typography and page layout\"):\n" + string.Join("\n", offences));
    }

    [Fact]
    public void The_font_size_rule_finds_sizes_outside_the_type_tokens()
    {
        const string css = """
                           .a { font: var(--zauber-type-label) var(--zauber-font-sans); font-size: var(--zauber-size-icon-sm); }
                           .b { font-size: 0.875rem; line-height: 1.25rem; }
                           .c { font: 500 14px/20px Inter; font-size: var(--rz-body-font-size); line-height: 1; }
                           /* .d { font-size: 12px; } a comment */
                           @media (max-width: 768px) { .e { font: inherit; line-height: var(--zauber-size-icon); font-size: 1em; } }
                           :root { --rz-body-font-size: 0.875rem; }
                           .f { font-size: var(--zc-picker-item-icon-size, var(--zauber-space-6)); }
                           .g { font-size: var(--zc-picker-item-icon-size); }
                           """;
        Assert.Equal(["font-size: 0.875rem", "line-height: 1.25rem", "font: 500 14px/20px Inter",
            "font-size: var(--rz-body-font-size)", "font-size: 1em", "font-size: var(--zc-picker-item-icon-size)"],
            FontSizeOffences(css));
    }

    // ---- The rules can fail: each finds what it is for and passes what it allows ----

    [Fact]
    public void The_inline_font_rule_finds_font_declarations_in_a_style()
    {
        const string markup = """
                              <RadzenLabel Style="font-weight: 600;font-size: 14px;" Text="x"/>
                              <span style="width: 100%; FONT: inherit">a</span>
                              <div style="@($"line-height: {h}px")">b</div>
                              <div style="margin: 0; padding: 0">c</div>
                              """;
        Assert.Equal(["font-weight: 600", "font-size: 14px", "font: inherit", "line-height: {h}px"],
            InlineFontOffences(markup).Select(o => o.Snippet));
    }

    [Fact]
    public void The_raw_heading_rule_finds_h1_to_h6_but_not_header_or_hr()
    {
        const string markup = """
                              <h3 class="bm-title">t</h3><h5>x</h5>
                              <header></header><hr/><h7>no</h7><AdminHeading Role="AdminHeadingRole.Group">g</AdminHeading>
                              """;
        Assert.Equal(["<h3>", "<h5>"], RawHeadingOffences(markup).Select(o => o.Snippet));
    }

    [Fact]
    public void The_display_text_style_rule_finds_radzen_headings_and_display_styles()
    {
        const string markup = """
                              <RadzenText TextStyle="TextStyle.H6">a</RadzenText>
                              <RadzenText TextStyle="TextStyle.DisplayH3">b</RadzenText>
                              <RadzenText TextStyle="TextStyle.Caption">c</RadzenText>
                              <RadzenText TextStyle="TextStyle.Subtitle1">d</RadzenText>
                              """;
        Assert.Equal(["TextStyle.H6", "TextStyle.DisplayH3"], DisplayTextStyleOffences(markup).Select(o => o.Snippet));
    }

    [Fact]
    public void The_tailwind_rule_finds_type_and_palette_utilities_but_not_layout_ones()
    {
        const string markup = """
                              <div class="flex mt-2 text-center p-4 text-sm/6 font-semibold hover:text-gray-500 bg-red-50/50 tracking-tight">
                              <h2 class="text-2xl leading-6 border-slate-200 text-white font-mono">
                              @{ var c = "text-red-800"; }
                              <div class="text-ellipsis font-[600] w-[30px] gap-2 bg-[#fff] text-[13px]">
                              """;
        Assert.Equal(["text-sm", "font-semibold", "text-gray-500", "bg-red-50", "tracking-tight", "text-2xl",
                "leading-6", "border-slate-200", "text-white", "font-mono", "text-red-800", "font-[600]", "bg-[#fff]", "text-[13px]"],
            TailwindOffences(markup).Select(o => o.Snippet));
    }

    [Fact]
    public void The_colour_rule_finds_hex_rgb_and_named_colours_but_not_a_var_fallback()
    {
        const string markup = """
                              <RadzenRow Style="border-bottom: 1px solid #e3e3e3"/>
                              <RadzenIcon Style="font-weight:300; color:dimgray"/>
                              <div style="color: var(--rz-text-color, #333); background: transparent">ok</div>
                              <style>.x { background: rgba(0,0,0,.5); color: currentColor; }</style>
                              """;
        Assert.Equal(["border-bottom: 1px solid #e3e3e3", "color: dimgray", "background: rgba(0,0,0,.5)"],
            ColourOffences(markup, isCss: false).Select(o => o.Snippet));

        const string css = """
                           /* color: red in a comment */
                           .a { color: red; border: 1px solid var(--rz-base-300, #e0e0e0); }
                           @media (min-width: 10px) { .b:hover { background-color: #FFF; outline: 2px solid var(--rz-primary); } }
                           """;
        Assert.Equal(["color: red", "background-color: #fff"], ColourOffences(css, isCss: true).Select(o => o.Snippet));
    }

    [Fact]
    public void The_class_rule_finds_a_class_nothing_defines()
    {
        var defined = new HashSet<string>(StringComparer.Ordinal) { "rz-p-1", "hover:bg-gray-50", "zauber-label", "w-1/2" };
        const string markup = """
                              <div class="rz-p-1 text-muted @(_open ? "is-open" : "") @Css hover:bg-gray-50 w-1/2">
                              <RadzenText Class="zauber-label rz-text-success">x</RadzenText>
                              """;
        Assert.Equal(["text-muted", "rz-text-success"], UnknownClassOffences(markup, defined).Select(o => o.Snippet));
    }

    [Fact]
    public void The_class_rule_reads_the_classes_css_defines_and_radzen_s_theme()
    {
        var defined = DefinedClasses();
        Assert.Contains("rz-p-1", defined);            // Radzen's Standard theme
        Assert.Contains("rz-sr-only", defined);
        Assert.Contains("zauber-page-title", defined); // zauber-components.css
        Assert.Contains("zauber-field-message", defined); // zauber-components.css (validation.css until R1.6)
        Assert.Contains("bm-title", defined);           // a .razor.css
        Assert.Contains("block-drop-zone", defined);    // a .razor.css (BlockListDropZone; a <style> block before R1.6)
        Assert.DoesNotContain("text-muted", defined);
        Assert.DoesNotContain("rz-text-success", defined);
        // Tailwind's build is gone from the admin (R1.6): its utilities are defined nowhere
        Assert.DoesNotContain("flex", defined);
        Assert.DoesNotContain("zauber-account-card", defined); // account.css: the admin does not load it

        // The account layout loads zauber-theme.css, zauber-components.css and account.css
        var account = DefinedClasses(forAccount: true);
        Assert.Contains("zauber-account-card", account);
        Assert.Contains("zauber-field-message", account);
        Assert.Contains("zauber-page-title", account);
    }

    // ---- The scan ----

    internal sealed record Offence(string Path, int Line, string Rule, string Snippet)
    {
        public string Key => $"{Path}:{Rule}:{Snippet}";
    }

    private static IEnumerable<Offence> Offences()
    {
        var adminDefined = DefinedClasses(forAccount: false);
        var accountDefined = DefinedClasses(forAccount: true);
        foreach (var (path, text, admin, css) in ScannedFiles())
        {
            IEnumerable<Offence> found;
            if (css)
            {
                found = ColourOffences(text, isCss: true);
            }
            else
            {
                found = InlineFontOffences(text)
                    .Concat(TailwindOffences(text))
                    .Concat(ColourOffences(text, isCss: false))
                    .Concat(UnknownClassOffences(text, admin ? adminDefined : accountDefined));
                if (admin)
                {
                    found = found.Concat(DisplayTextStyleOffences(text));
                    if (!RawHeadingAllowed.Contains(path))
                    {
                        found = found.Concat(RawHeadingOffences(text));
                    }
                }
            }

            foreach (var offence in found)
            {
                yield return offence with { Path = path };
            }
        }
    }

    private static readonly Regex StyleAttribute = new(@"(?<![\w-])(style|Style)\s*=\s*""", RegexOptions.Compiled);
    private static readonly Regex ClassAttribute = new(@"(?<![\w@-])(class|Class)\s*=\s*""", RegexOptions.Compiled);
    private static readonly Regex StyleBlock = new(@"<style[^>]*>(?<css>.*?)</style>", RegexOptions.Compiled | RegexOptions.Singleline);

    private static readonly HashSet<string> FontProperties = new(StringComparer.Ordinal)
    {
        "font", "font-size", "font-weight", "font-family", "font-style", "font-variant", "line-height", "letter-spacing"
    };

    internal static IEnumerable<Offence> InlineFontOffences(string text) =>
        from attribute in AttributeValues(text, StyleAttribute)
        from declaration in Declarations(StyleText(attribute.Value))
        where FontProperties.Contains(declaration.Property)
        select new Offence("", attribute.Line, InlineFont, declaration.ToString());

    private static readonly Regex Heading = new(@"<h(?<level>[1-6])(?=[\s>/])", RegexOptions.Compiled);

    internal static IEnumerable<Offence> RawHeadingOffences(string text) =>
        Heading.Matches(text).Select(m => new Offence("", LineOf(text, m.Index), RawHeading, $"<h{m.Groups["level"].Value}>"));

    private static readonly Regex DisplayStyle = new(@"TextStyle\.(?<style>(Display)?H[1-6])\b", RegexOptions.Compiled);

    internal static IEnumerable<Offence> DisplayTextStyleOffences(string text) =>
        DisplayStyle.Matches(text).Select(m => new Offence("", LineOf(text, m.Index), DisplayTextStyle, "TextStyle." + m.Groups["style"].Value));

    private const string Palette =
        "slate|gray|zinc|neutral|stone|red|orange|amber|yellow|lime|green|emerald|teal|cyan|sky|blue|indigo|violet|purple|fuchsia|pink|rose";

    private static readonly Regex Tailwind = new(
        @"(?<![\w\[-])(?<token>" +
        @"text-(xs|sm|base|lg|xl|[2-9]xl)" +
        @"|font-(thin|extralight|light|normal|medium|semibold|bold|extrabold|black|sans|serif|mono)" +
        @"|tracking-(tighter|tight|normal|wide|wider|widest)" +
        @"|leading-(none|tight|snug|normal|relaxed|loose|\d+)" +
        @"|(text|bg|border(-[trblxyse])?|ring|divide|fill|stroke|outline|decoration|placeholder|from|via|to|accent|caret|shadow)-(" + Palette + @")-(50|[1-9]00|950)" +
        @"|(text|bg|border)-(white|black)" +
        @"|(text|font|leading|tracking|bg|border(-[trblxyse])?|ring|fill|stroke|decoration|outline|from|via|to|accent|caret|shadow)-\[[^\]\s""]+\]" +
        @")(?![\w-])", RegexOptions.Compiled);

    internal static IEnumerable<Offence> TailwindOffences(string text) =>
        Tailwind.Matches(text).Select(m => new Offence("", LineOf(text, m.Index), TailwindTypeOrColour, m.Groups["token"].Value));

    internal static IEnumerable<Offence> ColourOffences(string text, bool isCss)
    {
        if (isCss)
        {
            var css = Regex.Replace(text, @"/\*.*?\*/", m => new string('\n', m.Value.Count(c => c == '\n')), RegexOptions.Singleline);
            foreach (var declaration in CssDeclarations(css, 0))
            {
                if (HasHardCodedColour(declaration.Value))
                {
                    yield return new Offence("", LineOf(css, declaration.Index), HardCodedColour, declaration.ToString());
                }
            }

            yield break;
        }

        foreach (var attribute in AttributeValues(text, StyleAttribute))
        {
            foreach (var declaration in Declarations(StyleText(attribute.Value)).Where(d => HasHardCodedColour(d.Value)))
            {
                yield return new Offence("", attribute.Line, HardCodedColour, declaration.ToString());
            }
        }

        foreach (Match block in StyleBlock.Matches(text))
        {
            var group = block.Groups["css"];
            foreach (var declaration in CssDeclarations(group.Value, group.Index).Where(d => HasHardCodedColour(d.Value)))
            {
                yield return new Offence("", LineOf(text, declaration.Index), HardCodedColour, declaration.ToString());
            }
        }
    }

    // CSS's named colours, but transparent and currentColor, which follow the theme
    private static readonly HashSet<string> NamedColours = new(
        ("aliceblue antiquewhite aqua aquamarine azure beige bisque black blanchedalmond blue blueviolet brown burlywood " +
         "cadetblue chartreuse chocolate coral cornflowerblue cornsilk crimson cyan darkblue darkcyan darkgoldenrod " +
         "darkgray darkgreen darkgrey darkkhaki darkmagenta darkolivegreen darkorange darkorchid darkred darksalmon " +
         "darkseagreen darkslateblue darkslategray darkslategrey darkturquoise darkviolet deeppink deepskyblue dimgray " +
         "dimgrey dodgerblue firebrick floralwhite forestgreen fuchsia gainsboro ghostwhite gold goldenrod gray grey " +
         "green greenyellow honeydew hotpink indianred indigo ivory khaki lavender lavenderblush lawngreen lemonchiffon " +
         "lightblue lightcoral lightcyan lightgoldenrodyellow lightgray lightgreen lightgrey lightpink lightsalmon " +
         "lightseagreen lightskyblue lightslategray lightslategrey lightsteelblue lightyellow lime limegreen linen " +
         "magenta maroon mediumaquamarine mediumblue mediumorchid mediumpurple mediumseagreen mediumslateblue " +
         "mediumspringgreen mediumturquoise mediumvioletred midnightblue mintcream mistyrose moccasin navajowhite navy " +
         "oldlace olive olivedrab orange orangered orchid palegoldenrod palegreen paleturquoise palevioletred " +
         "papayawhip peachpuff peru pink plum powderblue purple rebeccapurple red rosybrown royalblue saddlebrown " +
         "salmon sandybrown seagreen seashell sienna silver skyblue slateblue slategray slategrey snow springgreen " +
         "steelblue tan teal thistle tomato turquoise violet wheat white whitesmoke yellow yellowgreen")
        .Split(' '), StringComparer.Ordinal);

    private static readonly Regex ColourFunction = new(@"\b(rgba?|hsla?|hwb|lab|lch|oklab|oklch|color)\(", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex Hex = new(@"#[0-9a-fA-F]{3,8}\b", RegexOptions.Compiled);

    private static bool HasHardCodedColour(string value)
    {
        var bare = WithoutVarFallbacks(value);
        return Hex.IsMatch(bare) || ColourFunction.IsMatch(bare) ||
               Regex.Matches(bare, @"(?<![\w#-])[a-zA-Z]+(?![\w-])").Any(m => NamedColours.Contains(m.Value.ToLowerInvariant()));
    }

    // var(--name, fallback) is the theme's value with a fallback for a page without it: allowed, nested ones too
    private static string WithoutVarFallbacks(string value)
    {
        var result = new StringBuilder();
        for (var i = 0; i < value.Length; i++)
        {
            if (string.CompareOrdinal(value, i, "var(", 0, 4) == 0)
            {
                var depth = 0;
                for (; i < value.Length; i++)
                {
                    if (value[i] == '(')
                    {
                        depth++;
                    }
                    else if (value[i] == ')' && --depth == 0)
                    {
                        break;
                    }
                }

                result.Append(" var ");
                continue;
            }

            result.Append(value[i]);
        }

        return result.ToString();
    }

    internal static IEnumerable<Offence> UnknownClassOffences(string text, HashSet<string> defined)
    {
        foreach (var attribute in AttributeValues(text, ClassAttribute))
        {
            foreach (var token in StaticClassTokens(attribute.Value).Where(t => !defined.Contains(t) && !HookClasses.Contains(t)))
            {
                yield return new Offence("", attribute.Line, UnknownClass, token);
            }
        }
    }

    // The class names written out: a Razor expression (@x, @(…), @Method(…)) is the page's, not checked here
    private static IEnumerable<string> StaticClassTokens(string value)
    {
        var text = new StringBuilder();
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] != '@')
            {
                text.Append(value[i]);
                continue;
            }

            var j = i + 1;
            if (j < value.Length && value[j] == '(')
            {
                j = SkipParentheses(value, j);
            }
            else
            {
                while (j < value.Length && (char.IsLetterOrDigit(value[j]) || value[j] is '_' or '.'))
                {
                    j++;
                }

                if (j < value.Length && value[j] == '(')
                {
                    j = SkipParentheses(value, j);
                }
            }

            text.Append(' ');
            i = j - 1;
        }

        return text.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Where(token => Regex.IsMatch(token, @"^-?[A-Za-z_][\w:/.\[\]%-]*$"));
    }

    // The index after the ')' that closes the '(' at start
    private static int SkipParentheses(string value, int start)
    {
        var depth = 0;
        for (var i = start; i < value.Length; i++)
        {
            if (value[i] == '(')
            {
                depth++;
            }
            else if (value[i] == ')' && --depth == 0)
            {
                return i + 1;
            }
        }

        return value.Length;
    }

    /// <summary>
    /// Every class a stylesheet the admin (or the account layout) loads defines: ZauberCMS's own (wwwroot/css, but
    /// account.css for the admin; every .razor.css) and Radzen's Standard theme; and the names a script uses, which are
    /// hooks for it.
    /// </summary>
    internal static HashSet<string> DefinedClasses(bool forAccount = false)
    {
        var root = RepositoryRoot();
        var components = Path.Combine(root, ComponentsFolder);
        var defined = new HashSet<string>(StringComparer.Ordinal);
        var sheets = Directory.EnumerateFiles(Path.Combine(components, "wwwroot", "css"), "*.css")
            .Where(sheet => forAccount || !AccountOnlySheets.Contains(Path.GetFileName(sheet)))
            .Concat(SourceFiles(components, "*.razor.css"))
            .Append(RadzenThemeStylesheet(root));
        // A .razor file's own <style> block is a stylesheet too
        var styles = sheets.Select(File.ReadAllText).Concat(SourceFiles(components, "*.razor")
            .SelectMany(f => StyleBlock.Matches(File.ReadAllText(f)).Select(b => b.Groups["css"].Value)));
        foreach (var css in styles)
        {
            foreach (Match selector in Regex.Matches(css, @"\.((?:[A-Za-z0-9_-]|\\.)+)"))
            {
                defined.Add(Regex.Replace(selector.Groups[1].Value, @"\\(.)", "$1"));
            }
        }

        var scripts = Directory.EnumerateFiles(Path.Combine(components, "wwwroot", "js"), "*.js")
            .Concat(SourceFiles(components, "*.razor.js"));
        foreach (var script in scripts)
        {
            foreach (Match word in Regex.Matches(File.ReadAllText(script), @"[A-Za-z_][\w-]*"))
            {
                defined.Add(word.Value);
            }
        }

        return defined;
    }

    // The theme the admin uses (App.razor's RadzenTheme, Standard: Roadmap D505), from the Radzen package NuGet restored
    private static string RadzenThemeStylesheet(string root)
    {
        var props = File.ReadAllText(Path.Combine(root, "Directory.Packages.props"));
        var version = Regex.Match(props, @"Include=""Radzen.Blazor""\s+Version=""(?<v>[^""]+)""").Groups["v"].Value;
        var packages = Environment.GetEnvironmentVariable("NUGET_PACKAGES") is { Length: > 0 } folder
            ? folder
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
        var sheet = Path.Combine(packages, "radzen.blazor", version, "staticwebassets", "css", "standard-base.css");
        return File.Exists(sheet)
            ? sheet
            : throw new InvalidOperationException($"Radzen's theme is not at {sheet}: restore the solution first.");
    }

    private static readonly Regex LengthValue = new(@"(?<![\w-])-?\d*\.?\d+(px|rem|em|pt|%|vh|vw|ch|ex)(?![\w-])", RegexOptions.Compiled);

    // font only from a type token, font-size only from a token (or inherit), line-height never a length
    internal static List<string> FontSizeOffences(string css)
    {
        var text = Regex.Replace(css, @"/\*.*?\*/", " ", RegexOptions.Singleline);
        return CssDeclarations(text, 0)
            .Where(d => d.Property switch
            {
                "font" => d.Value != "inherit" && !d.Value.Contains("var(--zauber-type-", StringComparison.Ordinal),
                // A component's own size property (a size a page gives, RV-52) falls back to a token
                "font-size" => d.Value != "inherit" &&
                               !Regex.IsMatch(d.Value, @"^var\(--(zauber-[\w-]+|zc-[\w-]+,\s*var\(--zauber-[\w-]+\))\)$"),
                "line-height" => LengthValue.IsMatch(d.Value),
                _ => false
            })
            .Select(d => d.ToString())
            .ToList();
    }

    // The stylesheets ZauberCMS's admin and account pages load or build, as (repository path, text)
    private static IEnumerable<(string Path, string Css)> FontSizeSheets()
    {
        var root = RepositoryRoot();
        var components = Path.Combine(root, ComponentsFolder);
        var sheets = Directory.EnumerateFiles(Path.Combine(components, "wwwroot", "css"), "*.css")
            .Concat(SourceFiles(components, "*.razor.css"));
        foreach (var sheet in sheets)
        {
            yield return (Relative(root, sheet), File.ReadAllText(sheet));
        }

        foreach (var file in SourceFiles(components, "*.razor").Where(f => !FrontEndFiles.Contains(Relative(root, f))))
        {
            foreach (Match block in StyleBlock.Matches(File.ReadAllText(file)))
            {
                yield return (Relative(root, file), block.Groups["css"].Value);
            }
        }
    }

    private sealed record Declaration(string Property, string Value, int Index)
    {
        public override string ToString() => $"{Property}: {Value}";
    }

    // A style attribute's CSS: a Razor expression's string (@($"width: {w}px")) unwrapped
    private static string StyleText(string value)
    {
        var text = value.Trim();
        if (text.StartsWith("@(", StringComparison.Ordinal) && text.EndsWith(')'))
        {
            text = text[2..^1].Trim();
        }

        text = text.StartsWith("$\"", StringComparison.Ordinal) ? text[2..] : text.TrimStart('"');
        return text.TrimEnd('"');
    }

    // "a: b; c: d" -> (a, b), (c, d): the property in lower case, the value's spaces collapsed
    private static IEnumerable<Declaration> Declarations(string style, int offset = 0)
    {
        var index = 0;
        foreach (var part in style.Split(';'))
        {
            var colon = part.IndexOf(':', StringComparison.Ordinal);
            var property = colon > 0 ? Regex.Match(part[..colon], @"-?[A-Za-z][A-Za-z-]*\s*$").Value.Trim().ToLowerInvariant() : "";
            if (property.Length > 0)
            {
                var value = Regex.Replace(part[(colon + 1)..].Trim(), @"\s+", " ");
                if (value.Length > 0)
                {
                    yield return new Declaration(property, Normalise(property, value), offset + index);
                }
            }

            index += part.Length + 1;
        }
    }

    // A colour's hex in lower case, so #FFF and #fff are one offence
    private static string Normalise(string property, string value) =>
        property.Contains("color", StringComparison.Ordinal) || property is "background" or "border" or "outline"
            ? Hex.Replace(value, m => m.Value.ToLowerInvariant())
            : value;

    // The declarations inside a stylesheet's rules (the innermost braces: a rule inside @media too)
    private static IEnumerable<Declaration> CssDeclarations(string css, int offset) =>
        from block in Regex.Matches(css, @"\{(?<body>[^{}]*)\}")
        let body = block.Groups["body"]
        from declaration in Declarations(body.Value, offset + body.Index)
        select declaration;

    private sealed record AttributeValue(string Value, int Line);

    // The value of each such attribute: up to its closing quote outside a C# expression's parentheses
    private static IEnumerable<AttributeValue> AttributeValues(string text, Regex attribute)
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

            yield return new AttributeValue(text[start..end], LineOf(text, match.Index));
        }
    }

    private static int LineOf(string text, int index) => text.AsSpan(0, Math.Min(index, text.Length)).Count('\n') + 1;

    private static IEnumerable<(string Path, string Text, bool Admin, bool Css)> ScannedFiles()
    {
        var root = RepositoryRoot();
        var components = Path.Combine(root, ComponentsFolder);
        foreach (var folder in AdminFolders)
        {
            foreach (var file in SourceFiles(Path.Combine(components, folder), "*.razor"))
            {
                var path = Relative(root, file);
                if (!FrontEndFiles.Contains(path))
                {
                    yield return (path, RazorText(file), true, false);
                }
            }

            foreach (var file in SourceFiles(Path.Combine(components, folder), "*.razor.css"))
            {
                yield return (Relative(root, file), File.ReadAllText(file), true, true);
            }
        }

        foreach (var entry in AccountPaths)
        {
            var full = Path.Combine(components, entry);
            var files = Directory.Exists(full) ? SourceFiles(full, "*.razor") : [full];
            foreach (var file in files)
            {
                yield return (Relative(root, file), RazorText(file), false, false);
            }
        }
    }

    // Razor comments hold examples and old markup, not what is rendered; their lines are kept for the line numbers
    private static string RazorText(string file) =>
        Regex.Replace(File.ReadAllText(file), @"@\*.*?\*@|<!--.*?-->", m => new string('\n', m.Value.Count(c => c == '\n')),
            RegexOptions.Singleline);

    private static IEnumerable<string> SourceFiles(string folder, string pattern) =>
        Directory.EnumerateFiles(folder, pattern, SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal) &&
                        !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);

    private static string Relative(string root, string file) => Path.GetRelativePath(root, file).Replace('\\', '/');

    private static List<string> KnownOffenders() =>
        File.ReadAllLines(Path.Combine(RepositoryRoot(), KnownOffendersPath))
            .Select(line => line.TrimEnd())
            .Where(line => line.Length > 0 && !line.StartsWith('#'))
            .ToList();

    private static void WriteActualWhenAsked(List<Offence> actual)
    {
        if (Environment.GetEnvironmentVariable(WriteActualVariable) is { Length: > 0 } target)
        {
            File.WriteAllLines(target, actual.Select(o => o.Key).Order(StringComparer.Ordinal));
        }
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
