using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The UI redesign's design-system rules (Docs/ui-ux/UI-UX-GUIDE.md §2 rule 6, §5.4, §6.1, §14.2; Roadmap R1.7, D406,
/// RV-12), part of the one guard, with no list of known offenders: a rule fails on any offence and names its file and
/// line. Each rule is its own test, and each of its patterns has a sample it must flag and one it must pass
/// (<see cref="The_rules_flag"/>, <see cref="The_rules_pass"/>), so a pattern that stops matching is seen. The few
/// exceptions are in <see cref="Exemptions"/>, each with its reason, and each must still be needed.
/// <para>
/// Scanned (<see cref="DesignSystemFiles"/>): the admin UI in ZauberCMS.Components (its admin folders' .razor, .cs,
/// .razor.css and .razor.js; wwwroot/css and wwwroot/js), the account pages and the site fallback pages in the account
/// layout, the admin's head (App.razor, Routes.razor) and the installer's pages (ZauberCMS.Core/Installer/Components).
/// Not scanned: front-end markup a site renders, which is the site's own (<c>Shared/BootstrapPagination.razor</c>:
/// Bootstrap's pagination for a site's list pages, used by the sample site's blog, never by the admin), the starter
/// kits and ZauberCMS.Template.
/// </para>
/// </summary>
public partial class TypographyGuardTests
{
    internal const string Important = "important";
    internal const string InlineStyle = "inline-style";
    internal const string TailwindUtility = "tailwind-utility";
    internal const string RadzenSpacing = "radzen-spacing";
    internal const string StackGap = "stack-gap";
    internal const string RawColour = "raw-colour";
    internal const string OffVocabularyButton = "button";
    internal const string LightIcon = "light-icon";
    internal const string UnknownToken = "unknown-token";
    internal const string UnsetComponentProperty = "unset-component-property";

    private const string ThemeFile = ComponentsFolder + "/wwwroot/css/zauber-theme.css";
    private const string InstallerFolder = "ZauberCMS.Core/Installer/Components";

    // The files Save and publish is in: the one place the publish role (Success, filled) belongs (guide §6.1)
    private static readonly string[] PublishFiles = [ComponentsFolder + "/Admin/ContentSection/ContentEditor.razor"];

    /// <summary>One allowed offence: in this file, for this rule, an offence whose snippet holds this text.</summary>
    internal sealed record Exemption(string Path, string Rule, string Snippet, string Reason);

    internal static readonly Exemption[] Exemptions =
    [
        new(ComponentsFolder + "/Shared/FormProtectionFields.razor", InlineStyle, "position:absolute;left:-10000px",
            "The registration form's hidden anti-spam field: a site's own account layout may load no ZauberCMS " +
            "stylesheet, and the field must stay off screen without one."),
        new(ComponentsFolder + "/Account/Shared/StatusMessage.razor", InlineStyle, "@VisuallyHidden",
            "The status message's hidden kind (\"Error: \"), said by screen readers: it must stay hidden on an account " +
            "page whose layout (IAccountLayout) loads no ZauberCMS stylesheet."),
        new(ComponentsFolder + "/Shared/ZauberLogo.razor", InlineStyle, "Styles",
            "ZauberLogo's public Styles parameter: a site's own inline style, passed on as it was given (empty, no " +
            "attribute is written); ZauberCMS's own pages size the logo with CssClasses. Removing the parameter is " +
            "a public API break (Roadmap D18): Lee's call."),
        new(InstallerFolder + "/InstallerPage.razor", InlineStyle, "<style",
            "The installer's own stylesheet, written into its page: no static files are served before install."),
        new(InstallerFolder + "/InstallerAssets.cs", RawColour, "",
            "The installer's own stylesheet: it runs before the theme's static files exist, so it holds its colours."),
        new(ComponentsFolder + "/Shared/IconButton.razor", OffVocabularyButton, "ButtonStyle=\"@ButtonStyle\"",
            "IconButton passes on the role it is given: every IconButton is checked where it is used."),
        new(ComponentsFolder + "/Shared/AdminStateButton.razor", OffVocabularyButton, "ButtonStyle=\"@ButtonStyle\"",
            "AdminStateButton passes on the role it is given: every AdminStateButton is checked where it is used (R3.3).")
    ];

    // ---- The rules ----

    [Fact]
    public void No_important() => AssertNoOffence(ImportantOffences,
        "!important is never used (guide §5.4): give the rule a more specific selector, or set the --rz-* variable.");

    [Fact]
    public void No_inline_style() => AssertNoOffence(InlineStyleOffences,
        "No inline style (guide §2 rule 6, §5.4): layout goes in a class of the component's .razor.css or " +
        "zauber-components.css. A value only the component knows (a height, a colour from the data) is a component " +
        "custom property set inline, written out in the attribute: style=\"--zc-<component>-<name>: @value\".");

    [Fact]
    public void No_tailwind_utilities() => AssertNoOffence(TailwindOffences,
        "No Tailwind utilities in admin files (guide §5.4): use the zauber-* classes and the tokens.");

    [Fact]
    public void No_radzen_spacing_utilities() => AssertNoOffence(RadzenSpacingOffences,
        "No rz-p-*/rz-m-* utilities (guide §5.4): spacing comes from a class with a --zauber-space-* token.");

    [Fact]
    public void Stack_gaps_are_space_tokens() => AssertNoOffence(StackGapOffences,
        "A RadzenStack's or RadzenRow's Gap is a space token, Gap=\"var(--zauber-space-4)\" (guide §5.4), never a " +
        "unitless number or a raw length.");

    [Fact]
    public void No_raw_colour() => AssertNoOffence(RawColourOffences,
        "No raw hex or rgb()/hsl() colour outside zauber-theme.css's token block (guide §2 rule 5, §5.4): use " +
        "var(--zauber-color-*), even as a var() fallback.");

    [Fact]
    public void Buttons_use_the_vocabulary() => AssertNoOffence(ButtonOffences,
        "Every button is one role of the vocabulary (guide §6.1): Primary+Filled, Success+Filled (Save and publish " +
        "only), Base+Outlined, Base+Text, Danger+Filled, Danger+Flat+Lighter or Danger+Text (a panel's own delete, at its " +
        "footer's start); Medium or Small; an icon-only " +
        "button has an aria-label (IconButton: its Label). Its role must be readable here: enum values, not a variable.");

    [Fact]
    public void No_light_icon_style() => AssertNoOffence(LightIconOffences,
        "No IconStyle.Light (ZA-670): it is the theme's light colour, unreadable on the light canvas and surfaces. An " +
        "icon that steps back is zauber-icon-muted (zauber-components.css); one with a state takes its tone's token.");

    [Fact]
    public void Every_custom_property_used_exists() => AssertNoOffence(file => TokenOffences(file, TokenNames()),
        "Every --zauber-* is a token of Docs/ui-ux/tokens/tokens.json (guide §4, §5.5): a value only one component " +
        "has is a component custom property, --zc-<component>-<name>, set in that component's markup or CSS.");

    [Fact]
    public void Every_component_property_used_is_set_by_its_component()
    {
        var files = DesignSystemFiles().ToList();
        AssertNoOffence(file => ComponentPropertyOffences(file, files),
            "A var(--zc-*) is set (--zc-…: value) in the same component's markup, code or CSS (X.razor, X.razor.cs, " +
            "X.razor.css, X.razor.js), or, used in a shared stylesheet, there or inline in an admin component.");
    }

    [Fact]
    public void Every_exemption_is_still_needed()
    {
        var files = DesignSystemFiles().ToList();
        var stale = Exemptions
            .Where(exemption => !RuleOffences(exemption.Rule, files)
                .Any(o => o.Path == exemption.Path && o.Snippet.Contains(exemption.Snippet, StringComparison.Ordinal)))
            .Select(exemption => $"{exemption.Path} ({exemption.Rule}: {exemption.Snippet})")
            .ToList();
        Assert.True(stale.Count == 0, "These exemptions allow nothing any more: delete them.\n" + string.Join("\n", stale));
    }

    [Fact]
    public void The_scan_reads_every_kind_of_admin_file_and_leaves_out_the_front_end()
    {
        var paths = DesignSystemFiles().Select(f => f.Path).ToList();
        Assert.Contains(ComponentsFolder + "/Admin/ContentSection/ContentEditor.razor", paths);
        Assert.Contains(ComponentsFolder + "/Core/Extensions/TreeExtensions.cs", paths);
        Assert.Contains(paths, p => p.StartsWith(ComponentsFolder + "/Editors/", StringComparison.Ordinal) &&
                                    p.EndsWith(".razor.css", StringComparison.Ordinal));
        Assert.Contains(ComponentsFolder + "/Trees/BaseTree.razor.js", paths);
        Assert.Contains(ComponentsFolder + "/wwwroot/js/admin-accessibility.js", paths);
        Assert.Contains(ThemeFile, paths);
        Assert.Contains(ComponentsFolder + "/Account/Pages/Login.razor", paths);
        Assert.Contains(ComponentsFolder + "/Pages/NotFound404.razor", paths);
        Assert.Contains(InstallerFolder + "/InstallerPage.razor", paths);
        Assert.Contains(InstallerFolder + "/InstallerAssets.cs", paths);
        Assert.Contains("ZauberCMS/Components/App.razor", paths);
        Assert.DoesNotContain(ComponentsFolder + "/Shared/BootstrapPagination.razor", paths);
        Assert.DoesNotContain(paths, p => p.StartsWith("ZauberCMS.Template/", StringComparison.Ordinal));
    }

    // ---- Each pattern: a sample the rule must flag, and one it must pass ----

    [Theory]
    // !important, in CSS, in a style attribute, in C# and in a script
    [InlineData(Important, "a.css", ".a { color: var(--x) !important; }")]
    [InlineData(Important, "a.css", ".a { display: none ! IMPORTANT; }")]
    [InlineData(Important, "A.razor", "<div class=\"a\" style=\"display: none !important\"></div>")]
    [InlineData(Important, "A.cs", "const string Css = \"[hidden] { display: none !important; }\";")]
    [InlineData(Important, "a.js", "el.style.setProperty('display', 'none', 'important'); el.style.cssText = 'a: b !important';")]
    // Inline styles in every form: quoted, single-quoted, an expression, a component's Style, a builder's, a
    // dialog's or notification's options, an attribute dictionary, a <style> element
    [InlineData(InlineStyle, "A.razor", "<div style=\"margin: 0\"></div>")]
    [InlineData(InlineStyle, "A.razor", "<div style='margin: 0'></div>")]
    [InlineData(InlineStyle, "A.razor", "<div style=@Width></div>")]
    [InlineData(InlineStyle, "A.razor", "<div style=\"@Width\"></div>")]
    [InlineData(InlineStyle, "A.razor", "<span style=\"@($\"left: {x}px\")\"></span>")]
    [InlineData(InlineStyle, "A.razor", "<RadzenStack Style=\"gap: 4px\"/>")]
    [InlineData(InlineStyle, "A.razor", "<RadzenStack Style=@StackStyle/>")]
    [InlineData(InlineStyle, "A.razor", "<div style=\"--zc-a-height: 4px; width: 2px\"></div>")]
    [InlineData(InlineStyle, "A.razor", "<div style=\"--zauber-code-height: @(h)px\"></div>")]
    [InlineData(InlineStyle, "A.cs", "builder.AddAttribute(4, \"style\", \"opacity: 0.6\");")]
    [InlineData(InlineStyle, "A.cs", "builder.AddAttribute(seq++, \"style\", $\"width: {w}px\");")]
    [InlineData(InlineStyle, "A.cs", "builder.AddAttribute(i + 1, \"Style\", style);")]
    [InlineData(InlineStyle, "A.cs", "var options = new DialogOptions { Width = \"40rem\", Style = \"min-height: auto\" };")]
    [InlineData(InlineStyle, "A.razor", "@code { void N() => Notify(new NotificationMessage { Style = \"position: absolute\" }); }")]
    [InlineData(InlineStyle, "A.cs", "options.Style = Height;")]
    [InlineData(InlineStyle, "A.cs", "var attributes = new Dictionary<string, object> { { \"style\", \"margin: 0\" } };")]
    [InlineData(InlineStyle, "A.cs", "attributes[\"style\"] = \"margin: 0\";")]
    [InlineData(InlineStyle, "A.razor", "<style>.a { margin: 0; }</style>")]
    [InlineData(InlineStyle, "A.cs", "builder.OpenElement(0, \"style\");")]
    // Tailwind: in class attributes of every spelling, in a Razor expression's strings, in C# and in a script
    [InlineData(TailwindUtility, "A.razor", "<div class=\"zauber-row flex\"></div>")]
    [InlineData(TailwindUtility, "A.razor", "<div class='p-4'></div>")]
    [InlineData(TailwindUtility, "A.razor", "<RadzenStack Class=\"mt-2\"/>")]
    [InlineData(TailwindUtility, "A.razor", "<RadzenCard class=\"@(_open ? \"w-full\" : \"zauber-box\")\"/>")]
    [InlineData(TailwindUtility, "A.razor", "<RadzenDataGridColumn CssClass=\"text-center\"/>")]
    [InlineData(TailwindUtility, "A.razor", "<RadzenDataGridColumn HeaderCssClass=\"hover:bg-gray-50\"/>")]
    [InlineData(TailwindUtility, "A.razor", "<RadzenIcon IconClass=\"!text-sm\"/>")]
    [InlineData(TailwindUtility, "A.razor", "<div class=@(_x ? \"md:grid-cols-2\" : null)></div>")]
    [InlineData(TailwindUtility, "A.razor", "<div class=\"items-center justify-between gap-x-2 -mt-1\"></div>")]
    [InlineData(TailwindUtility, "A.razor", "<span class=\"truncate rounded-md border shadow-sm\"></span>")]
    [InlineData(TailwindUtility, "A.razor", "<span class=\"w-[30px] min-w-0 hidden sm:block\"></span>")]
    [InlineData(TailwindUtility, "A.cs", "builder.AddAttribute(2, \"class\", \"flex items-center\");")]
    [InlineData(TailwindUtility, "A.cs", "builder.AddAttribute(2, \"class\", selected ? \"zauber-a\" : \"opacity-50\");")]
    [InlineData(TailwindUtility, "A.cs", "builder.AddAttribute(2, nameof(RadzenText.Class), \"mb-4\");")]
    [InlineData(TailwindUtility, "A.cs", "var options = new DialogOptions { CssClass = \"overflow-hidden\" };")]
    [InlineData(TailwindUtility, "A.cs", "var css = new Dictionary<string, object> { { \"class\", \"space-y-2\" } };")]
    [InlineData(TailwindUtility, "a.js", "button.classList.add('hidden');")]
    [InlineData(TailwindUtility, "a.js", "row.classList.toggle(\"bg-white\", on);")]
    [InlineData(TailwindUtility, "a.js", "node.className = 'zauber-x font-bold';")]
    [InlineData(TailwindUtility, "a.js", "el.setAttribute('class', 'inline-flex');")]
    [InlineData(TailwindUtility, "a.js", "list.innerHTML = `<li class=\"px-2\">${name}</li>`;")]
    [InlineData(TailwindUtility, "a.css", ".zauber-a { @apply flex items-center; }")]
    [InlineData(TailwindUtility, "a.css", "@tailwind utilities;")]
    [InlineData(TailwindUtility, "a.css", ".zauber-a { color: theme('colors.gray.500'); }")]
    // Radzen's spacing utilities
    [InlineData(RadzenSpacing, "A.razor", "<RadzenStack class=\"rz-p-4\"/>")]
    [InlineData(RadzenSpacing, "A.razor", "<RadzenText Class=\"rz-mb-0 zauber-label\"/>")]
    [InlineData(RadzenSpacing, "A.razor", "<RadzenRow class=\"@(_x ? \"rz-px-2\" : \"\")\"/>")]
    [InlineData(RadzenSpacing, "A.razor", "<RadzenColumn class=\"rz-ms-auto rz-pt-sm-4\"/>")]
    [InlineData(RadzenSpacing, "A.cs", "builder.AddAttribute(1, \"class\", \"rz-my-2\");")]
    // A RadzenStack's (or Row's) gap
    [InlineData(StackGap, "A.razor", "<RadzenStack Gap=\"8\"/>")]
    [InlineData(StackGap, "A.razor", "<RadzenStack Orientation=\"Orientation.Horizontal\" Gap=\"0.5\">")]
    [InlineData(StackGap, "A.razor", "<RadzenStack Gap=\"1rem\"/>")]
    [InlineData(StackGap, "A.razor", "<RadzenRow Gap=\"8px\" RowGap=\"var(--zauber-space-2)\"/>")]
    [InlineData(StackGap, "A.razor", "<RadzenRow RowGap=\"4\"/>")]
    [InlineData(StackGap, "A.razor", "<RadzenStack Gap=\"@StackGapValue\"/>")]
    // Raw colours: hex (also a var() fallback), rgb() and hsl(), in markup, CSS, C# and scripts
    [InlineData(RawColour, "a.css", ".a { color: #fff; }")]
    [InlineData(RawColour, "a.css", ".a { border: 1px solid var(--rz-base-300, #e0e0e0); }")]
    [InlineData(RawColour, "a.css", ".a { background: rgba(0, 0, 0, .5); }")]
    [InlineData(RawColour, "a.css", ".a { color: hsl(220 10% 20%); }")]
    [InlineData(RawColour, "A.razor", "<RadzenColorPicker Value=\"#336699\"/>")]
    [InlineData(RawColour, "A.razor", "<svg><path fill=\"#F2B544\"/></svg>")]
    [InlineData(RawColour, "A.cs", "private const string Fallback = \"#3B55E6CC\";")]
    [InlineData(RawColour, "a.js", "ctx.fillStyle = 'rgb(255, 0, 0)';")]
    // Buttons outside the vocabulary
    [InlineData(OffVocabularyButton, "A.razor", "<RadzenButton ButtonStyle=\"ButtonStyle.Light\" Text=\"Go\"/>")]
    [InlineData(OffVocabularyButton, "A.razor", "<RadzenButton ButtonStyle=\"ButtonStyle.Secondary\" Text=\"Go\"/>")]
    [InlineData(OffVocabularyButton, "A.razor", "<RadzenButton ButtonStyle=\"ButtonStyle.Primary\" Variant=\"Variant.Outlined\" Text=\"Go\"/>")]
    [InlineData(OffVocabularyButton, "A.razor", "<RadzenButton ButtonStyle=\"ButtonStyle.Danger\" Variant=\"Variant.Flat\" Text=\"Delete\"/>")]
    [InlineData(OffVocabularyButton, "A.razor", "<RadzenButton ButtonStyle=\"ButtonStyle.Success\" Text=\"@L[\"general_save\"]\"/>")]
    [InlineData(OffVocabularyButton, "A.razor", "<RadzenButton Size=\"ButtonSize.ExtraSmall\" Text=\"Go\"/>")]
    [InlineData(OffVocabularyButton, "A.razor", "<RadzenButton Size=\"ButtonSize.Large\" Text=\"Go\"/>")]
    [InlineData(OffVocabularyButton, "A.razor", "<RadzenButton ButtonStyle=\"@(_x ? ButtonStyle.Base : ButtonStyle.Dark)\" Variant=\"Variant.Text\" Text=\"Go\"/>")]
    [InlineData(OffVocabularyButton, "A.razor", "<RadzenButton ButtonStyle=\"@Role\" Text=\"Go\"/>")]
    [InlineData(OffVocabularyButton, "A.razor", "<RadzenButton Icon=\"close\" ButtonStyle=\"ButtonStyle.Base\" Variant=\"Variant.Text\" Click=@(args => Close())/>")]
    [InlineData(OffVocabularyButton, "A.razor", "<RadzenButton Icon=\"close\" Text=\"\" ButtonStyle=\"ButtonStyle.Base\" Variant=\"Variant.Text\"/>")]
    [InlineData(OffVocabularyButton, "A.razor", "<IconButton Icon=\"close\" Label=\"Close\" ButtonStyle=\"ButtonStyle.Info\"/>")]
    [InlineData(OffVocabularyButton, "A.razor", "<IconButton Icon=\"close\" Label=\"Close\" Size=\"ButtonSize.ExtraSmall\"/>")]
    [InlineData(OffVocabularyButton, "A.razor", "<IconButton Icon=\"close\" Click=\"@Close\"/>")]
    [InlineData(OffVocabularyButton, "A.razor", "<RadzenSplitButton ButtonStyle=\"ButtonStyle.Warning\" Text=\"Create\"/>")]
    [InlineData(OffVocabularyButton, "A.cs", "builder.OpenComponent<RadzenButton>(0);")]
    // A light icon, in markup, in a conditional and in code
    [InlineData(LightIcon, "A.razor", "<RadzenIcon Icon=\"lock_outline\" IconStyle=\"IconStyle.Light\"/>")]
    [InlineData(LightIcon, "A.razor", "<RadzenIcon Icon=\"schedule\" IconStyle=\"@(_late ? IconStyle.Danger : IconStyle.Light)\"/>")]
    [InlineData(LightIcon, "A.cs", "builder.AddAttribute(3, \"IconStyle\", IconStyle.Light);")]
    // Custom properties: a --zauber-* that is not a token, a --zc-* nothing in the component sets
    [InlineData(UnknownToken, "a.css", ".a { height: var(--zauber-code-height); }")]
    [InlineData(UnknownToken, "A.razor", "<div style=\"--zauber-swatch-colour: @c\"></div>")]
    [InlineData(UnknownToken, "A.cs", "string Focal => $\"--zauber-focal-x:{x}%\";")]
    [InlineData(UnknownToken, "a.css", ".a { padding: var(--zauber-space-99); }")]
    [InlineData(UnsetComponentProperty, "A.razor.css", ".a { height: var(--zc-a-height); }")]
    [InlineData(UnsetComponentProperty, "A.razor", "<div class=\"zauber-a\"><span style=\"--zc-a-width: 1px\"></span></div>@* uses --zc-a-height *@<i class=\"x\" data-x=\"var(--zc-a-height)\"></i>")]
    public void The_rules_flag(string rule, string file, string sample)
    {
        var offences = SampleOffences(rule, file, sample);
        Assert.True(offences.Count > 0, $"{rule} did not flag: {sample}");
        Assert.All(offences, o => Assert.Equal(1, o.Line));
    }

    [Theory]
    [InlineData(Important, "a.css", "/* never !important */ .a { color: var(--x); }")]
    [InlineData(Important, "A.razor", "@* not !important *@ <div class=\"important\"></div>")]
    [InlineData(Important, "A.cs", "// say why it is not !important\nvar important = true;")]
    [InlineData(InlineStyle, "A.razor", "<div style=\"--zc-code-editor-height: @(SettingsModel.Height)px\"></div>")]
    [InlineData(InlineStyle, "A.razor", "<span style=\"--zc-swatch-colour: @colour; --zc-swatch-size: 2px;\"></span>")]
    [InlineData(InlineStyle, "A.razor", "<span style='--zc-a-x: 1'></span>")]
    [InlineData(InlineStyle, "A.cs", "builder.AddAttribute(4, \"style\", $\"--zc-tree-indent: {level}\");")]
    [InlineData(InlineStyle, "A.razor", "<RadzenButton ButtonStyle=\"ButtonStyle.Base\" IconStyle=\"IconStyle.Primary\" BadgeStyle=\"BadgeStyle.Info\"/>")]
    [InlineData(InlineStyle, "A.razor", "<div data-style=\"x\" class=\"a\">@* <div style=\"in a comment\"></div> *@</div>")]
    [InlineData(InlineStyle, "A.razor", "@code { [Parameter] public string? Style { get; set; } = null; bool _x = Style == null; }")]
    [InlineData(InlineStyle, "A.cs", "/// <summary>Never style=\"…\"</summary>\nvar styles = Styles.Count;")]
    [InlineData(InlineStyle, "A.razor", "<RadzenText TextStyle=\"TextStyle.Body2\" Style=\"\"/>")]
    [InlineData(TailwindUtility, "A.razor", "<div class=\"zauber-row zauber-truncate rz-sr-only block-list-item drop-zone-icon\"></div>")]
    [InlineData(TailwindUtility, "A.razor", "<RadzenCard class=\"@(_open ? \"is-open\" : \"\") @Css zauber-box\"/>")]
    [InlineData(TailwindUtility, "A.razor", "<RadzenButton ButtonStyle=\"ButtonStyle.Base\" Class=\"zauber-section-link\" Text=\"Hidden\"/>")]
    [InlineData(TailwindUtility, "A.cs", "builder.AddAttribute(2, \"class\", \"zauber-tree-pending\"); var text = \"flex\";")]
    [InlineData(TailwindUtility, "a.js", "row.classList.add('is-dragging'); const hidden = 'hidden';")]
    [InlineData(TailwindUtility, "a.css", "/* @tailwind utilities; */ .flex-row-reverse-x { display: flex; } .zauber-a { color: var(--zauber-color-text); }")]
    [InlineData(RadzenSpacing, "A.razor", "<div class=\"rz-panel rz-menu rz-pager rz-mega zauber-p\"></div>")]
    [InlineData(StackGap, "A.razor", "<RadzenStack Gap=\"var(--zauber-space-4)\"/>")]
    [InlineData(StackGap, "A.razor", "<RadzenStack Gap=\"0\"/><RadzenRow Gap=\"var(--zc-grid-gap)\"/><RadzenDataGrid PageSize=\"8\"/>")]
    [InlineData(RawColour, "A.razor", "<a href=\"#main\">Skip</a> <a href=\"#content-12\">x</a> <span>&#8203;</span>")]
    [InlineData(RawColour, "a.css", ".a { color: var(--zauber-color-text); } /* #fff in a comment */ #db-string:checked { }")]
    [InlineData(RawColour, "A.cs", "#nullable enable\nvar id = \"#\" + Id;")]
    [InlineData(OffVocabularyButton, "A.razor", "<RadzenButton Text=\"Create\"/>")]
    [InlineData(OffVocabularyButton, "A.razor", "<RadzenButton ButtonStyle=\"ButtonStyle.Base\" Variant=\"Variant.Outlined\" Size=\"ButtonSize.Small\" Text=\"Cancel\"/>")]
    [InlineData(OffVocabularyButton, "A.razor", "<RadzenButton ButtonStyle=\"ButtonStyle.Base\" Variant=\"Variant.Text\" Icon=\"close\" aria-label=\"@L[\"general_close\"]\"/>")]
    [InlineData(OffVocabularyButton, "A.razor", "<RadzenButton ButtonStyle=\"ButtonStyle.Danger\" Variant=\"Variant.Flat\" Shade=\"Shade.Lighter\" Text=\"Empty\"/>")]
    [InlineData(OffVocabularyButton, "A.razor", "<RadzenButton ButtonStyle=\"ButtonStyle.Danger\" Text=\"Delete\" Click=@(args => Delete())/>")]
    [InlineData(OffVocabularyButton, "A.razor", "<RadzenButton ButtonStyle=\"@(_x ? ButtonStyle.Base : ButtonStyle.Primary)\" Variant=\"@(_x ? Variant.Outlined : Variant.Filled)\" Text=\"Go\"/>")]
    [InlineData(OffVocabularyButton, "A.razor", "<RadzenButton Icon=\"add\" ButtonStyle=\"ButtonStyle.Base\" Variant=\"Variant.Text\">Add</RadzenButton>")]
    [InlineData(OffVocabularyButton, "A.razor", "<IconButton Icon=\"close\" Label=\"Close\"/><IconButton Icon=\"up\" Label=\"Up\" Size=\"ButtonSize.Small\"/>")]
    [InlineData(OffVocabularyButton, "A.razor", "<RadzenButtonGroup/><RadzenSplitButtonItem Text=\"Unpublish\"/>")]
    [InlineData(LightIcon, "A.razor", "<RadzenIcon Icon=\"lock_outline\" class=\"zauber-icon-muted\"/><RadzenButton ButtonStyle=\"ButtonStyle.Base\" Variant=\"Variant.Text\" Text=\"Light\"/>")]
    [InlineData(LightIcon, "A.razor", "@* IconStyle.Light was here *@<RadzenIcon Icon=\"info\" IconStyle=\"IconStyle.Info\"/>")]
    [InlineData(UnknownToken, "a.css", ".a { padding: var(--zauber-space-4); color: var(--zauber-color-text-secondary); z-index: var(--zauber-z-menu); }")]
    [InlineData(UnsetComponentProperty, "A.razor", "<div style=\"--zc-a-height: 4px\"><i class=\"x\" data-x=\"var(--zc-a-height)\"></i></div>")]
    public void The_rules_pass(string rule, string file, string sample)
    {
        var offences = SampleOffences(rule, file, sample);
        Assert.True(offences.Count == 0, $"{rule} flagged: {string.Join("; ", offences.Select(o => o.Snippet))}");
    }

    [Fact]
    public void The_publish_role_is_only_for_save_and_publish()
    {
        const string publish = "<RadzenButton ButtonStyle=\"ButtonStyle.Success\" Variant=\"Variant.Filled\" Text=\"@L[\"content_saveAndPublish\"]\"/>";
        Assert.Empty(ButtonOffences(new SourceFile(PublishFiles[0], publish, SourceKind.Razor)));
        Assert.NotEmpty(ButtonOffences(new SourceFile(ComponentsFolder + "/Admin/Other.razor", publish, SourceKind.Razor)));
        Assert.NotEmpty(ButtonOffences(new SourceFile(PublishFiles[0],
            "<RadzenButton ButtonStyle=\"ButtonStyle.Success\" Text=\"@L[\"general_save\"]\"/>", SourceKind.Razor)));

        // The ▾ of Save and publish (R3.6), named by its aria-label: there only
        const string toggle = "<RadzenButton ButtonStyle=\"ButtonStyle.Success\" Variant=\"Variant.Filled\" Icon=\"expand_more\" " +
                              "aria-label=\"@L[\"content_publishOptions\"]\"/>";
        Assert.Empty(ButtonOffences(new SourceFile(PublishFiles[0], toggle, SourceKind.Razor)));
        Assert.NotEmpty(ButtonOffences(new SourceFile(ComponentsFolder + "/Admin/Other.razor", toggle, SourceKind.Razor)));
        Assert.NotEmpty(ButtonOffences(new SourceFile(PublishFiles[0],
            "<RadzenButton ButtonStyle=\"ButtonStyle.Success\" Variant=\"Variant.Filled\" Icon=\"add\" aria-label=\"@L[\"general_add\"]\"/>",
            SourceKind.Razor)));
    }

    [Fact]
    public void A_shared_stylesheet_s_component_property_may_be_set_inline_by_an_admin_component()
    {
        var sheet = new SourceFile(ComponentsFolder + "/wwwroot/css/zauber-components.css",
            ".zauber-swatch { background: var(--zc-swatch-colour); }", SourceKind.Css);
        var setter = new SourceFile(ComponentsFolder + "/Editors/Picker.razor",
            "<span class=\"zauber-swatch\" style=\"--zc-swatch-colour: @c\"></span>", SourceKind.Razor);
        Assert.Empty(ComponentPropertyOffences(sheet, [sheet, setter]));
        Assert.NotEmpty(ComponentPropertyOffences(sheet, [sheet]));

        // A component's .razor.css reads what its own .razor sets, not another component's
        var css = new SourceFile(ComponentsFolder + "/Editors/Picker.razor.css",
            ".zauber-swatch { background: var(--zc-swatch-colour); }", SourceKind.Css);
        var other = new SourceFile(ComponentsFolder + "/Editors/Other.razor", setter.Text, SourceKind.Razor);
        Assert.Empty(ComponentPropertyOffences(css, [css, setter]));
        Assert.NotEmpty(ComponentPropertyOffences(css, [css, other]));
    }

    [Fact]
    public void The_theme_s_token_block_holds_its_raw_colours_but_its_selector_layer_does_not()
    {
        const string theme = """
                             :root { --zauber-color-canvas: #F4F5F7; --rz-on-danger: #FFFFFF; }
                             /* ====
                                Selector layer, written against Radzen.Blazor 13.4.0
                                ==== */
                             .rz-button { color: #fff; }
                             """;
        var offences = RawColourOffences(Source(ThemeFile, theme)).ToList();
        Assert.Equal(5, Assert.Single(offences).Line);
    }

    /// <summary>
    /// "Fails on a seeded violation" (R1.7): one violation of each rule, added to a real admin file, is found at its
    /// line by the scan the rule's test runs.
    /// </summary>
    [Theory]
    [InlineData(Important, "ZauberCMS.Components/Shared/AdminFooterActions.razor", "<div class=\"zauber-a\" style=\"--zc-a-b: 1 !important\"></div>")]
    [InlineData(InlineStyle, "ZauberCMS.Components/Shared/AdminFooterActions.razor", "<div style=\"margin: 0\"></div>")]
    [InlineData(TailwindUtility, "ZauberCMS.Components/Shared/AdminFooterActions.razor", "<div class=\"flex gap-2\"></div>")]
    [InlineData(RadzenSpacing, "ZauberCMS.Components/Shared/AdminFooterActions.razor", "<div class=\"rz-p-2\"></div>")]
    [InlineData(StackGap, "ZauberCMS.Components/Shared/AdminFooterActions.razor", "<RadzenStack Gap=\"4\"/>")]
    [InlineData(RawColour, "ZauberCMS.Components/Shared/AdminFooterActions.razor", "<RadzenColorPicker Value=\"#ff0000\"/>")]
    [InlineData(OffVocabularyButton, "ZauberCMS.Components/Shared/AdminFooterActions.razor", "<RadzenButton ButtonStyle=\"ButtonStyle.Light\" Text=\"x\"/>")]
    [InlineData(LightIcon, "ZauberCMS.Components/Shared/AdminFooterActions.razor", "<RadzenIcon Icon=\"lock\" IconStyle=\"IconStyle.Light\"/>")]
    [InlineData(UnknownToken, "ZauberCMS.Components/wwwroot/css/zauber-components.css", ".zauber-a { color: var(--zauber-colour-ink); }")]
    [InlineData(UnsetComponentProperty, "ZauberCMS.Components/Shared/AdminFooterActions.razor", "<i class=\"zauber-a\" data-a=\"var(--zc-footer-nothing)\"></i>")]
    public void Each_rule_fails_on_a_violation_seeded_into_a_real_file(string rule, string path, string violation)
    {
        var real = DesignSystemFiles().Single(f => f.Path == path);
        var line = real.Text.Count(c => c == '\n') + 2;
        var seeded = real with { Text = real.Text + "\n" + violation + "\n" };

        var offences = RuleOffences(rule, DesignSystemFiles().Where(f => f.Path != path).Append(seeded).ToList())
            .Where(o => o.Path == path && !IsExempt(o))
            .ToList();

        Assert.Contains(offences, o => o.Line == line);
    }

    // ---- The scan ----

    internal enum SourceKind { Razor, CSharp, Css, Js }

    /// <summary>
    /// A scanned file: its repository path, its text without comments (lines kept) and its kind; for zauber-theme.css,
    /// the lines of its token block, where its raw values belong.
    /// </summary>
    internal sealed record SourceFile(string Path, string Text, SourceKind Kind, int TokenBlockLines = 0);

    private static SourceFile Source(string path, string text)
    {
        var kind = KindOf(path);
        var tokenBlockLines = 0;
        if (path == ThemeFile)
        {
            var banner = text.IndexOf("Selector layer, written against", StringComparison.Ordinal);
            if (banner < 0)
            {
                throw new InvalidOperationException("zauber-theme.css has no selector-layer banner: the guard cannot tell its token block");
            }

            tokenBlockLines = LineOf(text, text.LastIndexOf("/*", banner, StringComparison.Ordinal)) - 1;
        }

        return new SourceFile(path, WithoutComments(text, kind), kind, tokenBlockLines);
    }

    private static List<Offence> SampleOffences(string rule, string file, string sample)
    {
        var source = Source(ComponentsFolder + "/Admin/" + file, sample);
        return RuleOffences(rule, [source]).Where(o => !IsExempt(o)).ToList();
    }

    private static IEnumerable<Offence> RuleOffences(string rule, List<SourceFile> files) => rule switch
    {
        UnknownToken => files.SelectMany(f => TokenOffences(f, TokenNames())),
        UnsetComponentProperty => files.SelectMany(f => ComponentPropertyOffences(f, files)),
        _ => files.SelectMany(rule switch
        {
            Important => ImportantOffences,
            InlineStyle => InlineStyleOffences,
            TailwindUtility => TailwindOffences,
            RadzenSpacing => RadzenSpacingOffences,
            StackGap => StackGapOffences,
            RawColour => RawColourOffences,
            OffVocabularyButton => ButtonOffences,
            LightIcon => (Func<SourceFile, IEnumerable<Offence>>)LightIconOffences,
            _ => throw new ArgumentOutOfRangeException(nameof(rule), rule, null)
        })
    };

    private static void AssertNoOffence(Func<SourceFile, IEnumerable<Offence>> find, string advice)
    {
        var offences = DesignSystemFiles().SelectMany(find).Where(o => !IsExempt(o)).ToList();
        Assert.True(offences.Count == 0, advice + " There is no list of known offenders (Roadmap D406).\n" +
                                         string.Join("\n", offences.Select(o => $"{o.Path}:{o.Line}    {o.Snippet}")));
    }

    private static bool IsExempt(Offence offence) =>
        Exemptions.Any(e => e.Path == offence.Path && e.Rule == offence.Rule &&
                            offence.Snippet.Contains(e.Snippet, StringComparison.Ordinal));

    private static readonly string[] DesignSystemFolders =
        ["Admin", "Editors", "Seo", "Shared", "ContextMenus", "Trees", "Modal", "Account", "Core"];

    private static readonly string[] DesignSystemSingleFiles =
    [
        ComponentsFolder + "/Pages/BlankLayout.razor", ComponentsFolder + "/Pages/NotFound404.razor",
        ComponentsFolder + "/Pages/MissingView.razor", ComponentsFolder + "/Pages/NewSite.razor",
        ComponentsFolder + "/ContentComponents/ContentBlockPreviewFallback.razor",
        "ZauberCMS/Components/App.razor", "ZauberCMS/Components/Routes.razor"
    ];

    private static readonly string[] SourceExtensions = [".razor", ".cs", ".css", ".js"];

    /// <summary>The admin's source files, without comments (guide §1's scope; see the class summary).</summary>
    internal static IEnumerable<SourceFile> DesignSystemFiles()
    {
        var root = RepositoryRoot();
        var components = Path.Combine(root, ComponentsFolder);
        var paths = DesignSystemFolders
            .SelectMany(folder => AllSourceFiles(Path.Combine(components, folder)))
            .Concat(Directory.EnumerateFiles(Path.Combine(components, "wwwroot", "css"), "*.css"))
            .Concat(Directory.EnumerateFiles(Path.Combine(components, "wwwroot", "js"), "*.js"))
            .Concat(AllSourceFiles(Path.Combine(root, InstallerFolder)))
            .Select(file => Relative(root, file))
            .Concat(DesignSystemSingleFiles.SelectMany(f => new[] { f, f + ".css", f + ".cs", f + ".js" }))
            .Where(path => File.Exists(Path.Combine(root, path)) && !FrontEndFiles.Contains(path))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);

        foreach (var path in paths)
        {
            yield return Source(path, File.ReadAllText(Path.Combine(root, path)));
        }
    }

    private static IEnumerable<string> AllSourceFiles(string folder) =>
        Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .Where(f => SourceExtensions.Contains(Path.GetExtension(f)))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal) &&
                        !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    private static SourceKind KindOf(string path) => Path.GetExtension(path) switch
    {
        ".razor" => SourceKind.Razor,
        ".cs" => SourceKind.CSharp,
        ".css" => SourceKind.Css,
        ".js" => SourceKind.Js,
        _ => throw new ArgumentException("Not a scanned kind of file: " + path, nameof(path))
    };

    // Comments hold examples and old markup, not what runs: blanked, their line breaks kept for the line numbers.
    // A "//" comment is one that starts a line or follows code's end (; { } )), so "https://…" in a string stays, and
    // a "/*" after a word, quote or slash is a path or a glob ("image/*"), not a comment.
    private static string WithoutComments(string text, SourceKind kind)
    {
        var patterns = kind switch
        {
            SourceKind.Css => @"/\*.*?\*/",
            SourceKind.Razor => @"@\*.*?\*@|<!--.*?-->|(?<![\w""'*/.])/\*.*?\*/|(?<=^[ \t]*|[;{})][ \t]+)//[^\n]*",
            _ => @"(?<![\w""'*/.])/\*.*?\*/|(?<=^[ \t]*|[;{})][ \t]+)//[^\n]*"
        };
        return Regex.Replace(text, patterns, m => new string('\n', m.Value.Count(c => c == '\n')),
            RegexOptions.Singleline | RegexOptions.Multiline);
    }

    // ---- !important ----

    // In a stylesheet, a style or a string; a script's style.setProperty(…, 'important') too
    private static readonly Regex ImportantPattern = new(@"!\s*important\b|setProperty\([^)]*['""]important['""]",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    internal static IEnumerable<Offence> ImportantOffences(SourceFile file) =>
        ImportantPattern.Matches(file.Text).Select(m => new Offence(file.Path, LineOf(file.Text, m.Index), Important, Excerpt(file.Text, m.Index)));

    // ---- Inline styles ----

    // A style attribute or property: style="…", style='…', style=@x, Style="…", Style = expression (C#)
    private static readonly Regex StyleAssignment = new(@"(?<![\w@-])(style|Style)\s*=(?![=>])\s*", RegexOptions.Compiled);

    // A render builder's style, an attribute dictionary's, a <style> element (markup, builder or a string)
    private static readonly Regex StyleAttributeName = new(
        @"AddAttribute\(\s*[^,()]+(\([^()]*\))?\s*,\s*""(style|Style)""\s*,\s*|\[\s*""(style|Style)""\s*\]\s*=\s*|\{\s*""(style|Style)""\s*,\s*",
        RegexOptions.Compiled);

    private static readonly Regex StyleElement = new(@"<style(?=[\s>])|OpenElement\(\s*[^,]+,\s*""style""\s*\)", RegexOptions.Compiled);

    internal static IEnumerable<Offence> InlineStyleOffences(SourceFile file)
    {
        if (file.Kind is SourceKind.Css or SourceKind.Js)
        {
            yield break;
        }

        foreach (var match in StyleAssignment.Matches(file.Text).Concat(StyleAttributeName.Matches(file.Text)))
        {
            var value = ReadValue(file.Text, match.Index + match.Length);
            if (!IsComponentPropertiesOnly(value))
            {
                yield return new Offence(file.Path, LineOf(file.Text, match.Index), InlineStyle, Excerpt(file.Text, match.Index));
            }
        }

        foreach (Match match in StyleElement.Matches(file.Text))
        {
            yield return new Offence(file.Path, LineOf(file.Text, match.Index), InlineStyle, Excerpt(file.Text, match.Index));
        }
    }

    // The value is written out and sets only component custom properties: "--zc-a: @x; --zc-b: 1px", or a C# string
    // literal that does; an expression (style="@Style") cannot be read here, so it is not
    private static bool IsComponentPropertiesOnly(Value value)
    {
        var text = value.Text.Trim();
        if (value.Form == ValueForm.Expression)
        {
            var literal = Regex.Match(text, @"^\$?@?""(?<s>[^""]*)""$");
            if (!literal.Success)
            {
                return text is "null" or "\"\"";
            }

            text = Regex.Replace(literal.Groups["s"].Value, @"\{[^{}]*\}", "x");
        }
        else
        {
            text = WithoutRazorExpressions(text, "x");
        }

        var declarations = text.Split(';').Select(d => d.Trim()).Where(d => d.Length > 0).ToList();
        return declarations.All(d => Regex.IsMatch(d, @"^--zc-[a-z0-9-]+\s*:\s*\S"));
    }

    // ---- Class strings: Tailwind and Radzen's spacing utilities ----

    // A class attribute or property: class, Class, CssClass, HeaderCssClass, IconClass … = value
    private static readonly Regex ClassAssignment = new(@"(?<![\w@-])(class|[A-Za-z]*Class)\s*=(?![=>])\s*", RegexOptions.Compiled);

    private static readonly Regex ClassAttributeName = new(
        @"AddAttribute\(\s*[^,()]+(\([^()]*\))?\s*,\s*(""(class|Class|[A-Za-z]*CssClass)""|nameof\([\w.]*Class\))\s*,\s*" +
        @"|\[\s*""class""\s*\]\s*=\s*|\{\s*""class""\s*,\s*",
        RegexOptions.Compiled);

    // A script's class strings: classList's arguments, className, setAttribute('class', …), and markup it writes
    private static readonly Regex ScriptClasses = new(
        @"classList\.(?:add|remove|toggle|replace|contains)\((?<v>[^)]*)\)|className\s*=\s*(?<v>[^;\n]+)" +
        @"|setAttribute\(\s*['""]class['""]\s*,(?<v>[^)]*)\)|class=\\?[""'](?<w>[^""'\\]*)",
        RegexOptions.Compiled);

    /// <summary>Every class name a file writes, with its line: in markup, in C#, in scripts and in a stylesheet's @apply.</summary>
    internal static IEnumerable<(string Name, int Line)> ClassNames(SourceFile file)
    {
        if (file.Kind == SourceKind.Css)
        {
            // Tailwind's own way into a stylesheet
            foreach (Match apply in Regex.Matches(file.Text, @"@apply\s+(?<v>[^;}]+)"))
            {
                foreach (var name in ClassTokensOf(apply.Groups["v"].Value))
                {
                    yield return (name, LineOf(file.Text, apply.Index));
                }
            }

            yield break;
        }

        if (file.Kind == SourceKind.Js)
        {
            foreach (Match match in ScriptClasses.Matches(file.Text))
            {
                var line = LineOf(file.Text, match.Index);
                var parts = match.Groups["w"].Success
                    ? [match.Groups["w"].Value]
                    : Regex.Matches(match.Groups["v"].Value, @"'([^']*)'|""([^""]*)""|`([^`]*)`")
                        .Select(m => m.Groups[1].Value + m.Groups[2].Value + m.Groups[3].Value);
                foreach (var name in parts.SelectMany(ClassTokensOf))
                {
                    yield return (name, line);
                }
            }

            yield break;
        }

        foreach (var match in ClassAssignment.Matches(file.Text).Concat(ClassAttributeName.Matches(file.Text)))
        {
            var line = LineOf(file.Text, match.Index);
            var value = ReadValue(file.Text, match.Index + match.Length);
            var literals = StringLiterals(value.Text);
            var written = value.Form == ValueForm.Expression ? [] : new[] { WithoutRazorExpressions(value.Text, " ") };
            foreach (var name in literals.Concat(written).SelectMany(ClassTokensOf))
            {
                yield return (name, line);
            }
        }
    }

    private static IEnumerable<string> ClassTokensOf(string text) =>
        text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Where(token => Regex.IsMatch(token, @"^!?-?[A-Za-z\[][\w:/.\[\]%&>*#(),-]*$"));

    internal static IEnumerable<Offence> TailwindOffences(SourceFile file)
    {
        // A stylesheet Tailwind builds: its directives are Tailwind's (R1.6 removed the build from the admin)
        if (file.Kind == SourceKind.Css)
        {
            foreach (Match directive in Regex.Matches(file.Text, @"@tailwind\s+[\w-]+|\btheme\(\s*['""]?[\w.-]+"))
            {
                yield return new Offence(file.Path, LineOf(file.Text, directive.Index), TailwindUtility, directive.Value);
            }
        }

        var ours = OwnClasses.Value;
        foreach (var (name, line) in ClassNames(file))
        {
            var utility = WithoutVariants(name);
            if (!ours.Contains(utility) && IsTailwindUtility(utility))
            {
                yield return new Offence(file.Path, line, TailwindUtility, name);
            }
        }
    }

    private static readonly Regex RadzenSpacingUtility = new(@"^rz-[pm][xytblrse]?-[\w-]+$", RegexOptions.Compiled);

    internal static IEnumerable<Offence> RadzenSpacingOffences(SourceFile file) =>
        ClassNames(file).Where(c => RadzenSpacingUtility.IsMatch(c.Name))
            .Select(c => new Offence(file.Path, c.Line, RadzenSpacing, c.Name));

    // "hover:", "sm:", "[&>*]:", and the "!" and "-" a utility may start with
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

        return token[start..].TrimStart('!').TrimStart('-');
    }

    private const string TailwindPalette =
        "slate|gray|zinc|neutral|stone|red|orange|amber|yellow|lime|green|emerald|teal|cyan|sky|blue|indigo|violet|purple|fuchsia|pink|rose";

    // Tailwind's utilities by family (v3), so the rule does not need Tailwind's build, which R1.6 removed: a size, a
    // fraction, a keyword or an arbitrary [value] after the family's prefix
    private const string TailwindValue = @"(\d+(\.\d+)?|\d+/\d+|px|auto|full|screen|min|max|fit|none|\[[^\]\s]+\])";

    private static readonly Regex TailwindPattern = new(
        "^(" +
        "block|inline-block|inline|flex|inline-flex|grid|inline-grid|contents|flow-root|hidden|table|table-row|table-cell|list-item" +
        "|static|fixed|absolute|relative|sticky|visible|invisible|isolate|container|sr-only|not-sr-only" +
        "|truncate|underline|overline|line-through|no-underline|uppercase|lowercase|capitalize|normal-case|italic|not-italic|antialiased" +
        "|grow|grow-0|shrink|shrink-0|transform|transform-none|transition|border|rounded|shadow|ring|outline|resize|grayscale|invert|blur" +
        $"|-?(p|px|py|pt|pr|pb|pl|ps|pe|m|mx|my|mt|mr|mb|ml|ms|me|gap|gap-x|gap-y|space-x|space-y|indent|inset|inset-x|inset-y|top|right|bottom|left|start|end|translate-x|translate-y)-{TailwindValue}" +
        "|space-[xy]-reverse" +
        $"|(w|h|min-w|min-h|max-w|max-h|size|basis)-({TailwindValue}|xs|sm|md|lg|xl|[2-7]xl|prose|svh|lvh|dvh)" +
        $"|(z|order|opacity|duration|delay|columns|line-clamp|rotate|scale|scale-x|scale-y|skew-x|skew-y)-({TailwindValue}|first|last)" +
        "|flex-(1|auto|initial|none|row|row-reverse|col|col-reverse|wrap|wrap-reverse|nowrap|grow|shrink|\\d+)" +
        "|(grid-cols|grid-rows|col-span|row-span|col-start|col-end|row-start|row-end|auto-cols|auto-rows)-[\\w\\[\\]/.-]+" +
        "|grid-flow-(row|col|dense|row-dense|col-dense)" +
        "|(justify|content)-(start|end|center|between|around|evenly|stretch|normal|baseline)" +
        "|(justify-items|justify-self|items|self|place-content|place-items|place-self)-(start|end|center|baseline|stretch|auto|between|around|evenly)" +
        "|text-(xs|sm|base|lg|xl|[2-9]xl|left|center|right|justify|start|end|ellipsis|clip|wrap|nowrap|balance|pretty)" +
        "|font-(thin|extralight|light|normal|medium|semibold|bold|extrabold|black|sans|serif|mono|\\[[^\\]]+\\])" +
        "|leading-(none|tight|snug|normal|relaxed|loose|\\d+|\\[[^\\]]+\\])|tracking-(tighter|tight|normal|wide|wider|widest|\\[[^\\]]+\\])" +
        "|whitespace-(normal|nowrap|pre|pre-line|pre-wrap|break-spaces)|break-(normal|words|all|keep)" +
        "|align-(baseline|top|middle|bottom|text-top|text-bottom|sub|super)|list-(none|disc|decimal|inside|outside)" +
        "|overflow(-[xy])?-(auto|hidden|clip|visible|scroll)|overscroll(-[xy])?-(auto|contain|none)" +
        "|object-(contain|cover|fill|none|scale-down|center|top|bottom|left|right)|aspect-(auto|square|video|\\[[^\\]]+\\])" +
        "|cursor-[a-z-]+|select-(none|text|all|auto)|pointer-events-(none|auto)|appearance-none|resize-(none|x|y)" +
        "|box-(border|content)|float-(left|right|none|start|end)|clear-(left|right|both|none)" +
        "|ease-(linear|in|out|in-out)|animate-(spin|ping|pulse|bounce|none)|origin-[a-z-]+" +
        "|transition-(all|colors|opacity|shadow|transform|none)" +
        "|border(-[trblxyse])?(-(0|2|4|8|solid|dashed|dotted|double|none|hidden|collapse|separate))?" +
        "|rounded(-(t|r|b|l|tl|tr|br|bl|s|e|ss|se|es|ee))?(-(none|sm|md|lg|xl|2xl|3xl|full))?" +
        "|shadow-(sm|md|lg|xl|2xl|inner|none)|ring-(\\d|inset)|ring-offset-\\d|outline-(none|dashed|dotted|double|\\d)|outline-offset-\\d" +
        "|divide-[xy](-\\d+)?(-reverse)?|drop-shadow(-\\w+)?|blur-\\w+" +
        $"|(text|bg|border(-[trblxyse])?|ring|ring-offset|divide|fill|stroke|outline|decoration|placeholder|from|via|to|accent|caret|shadow)-(({TailwindPalette})-(50|[1-9]00|950)|white|black|transparent|current|inherit|\\[[^\\]]+\\])(/\\d+)?" +
        ")$", RegexOptions.Compiled);

    private static bool IsTailwindUtility(string utility) => TailwindPattern.IsMatch(utility);

    // The classes ZauberCMS's own stylesheets and Radzen's theme define: one of these is not Tailwind's, whatever its name
    private static readonly Lazy<HashSet<string>> OwnClasses = new(() =>
    {
        var root = RepositoryRoot();
        var components = Path.Combine(root, ComponentsFolder);
        var sheets = Directory.EnumerateFiles(Path.Combine(components, "wwwroot", "css"), "*.css")
            .Concat(SourceFiles(components, "*.razor.css"))
            .Append(RadzenThemeStylesheet(root));
        return sheets.SelectMany(sheet => CssClassNames(File.ReadAllText(sheet))).ToHashSet(StringComparer.Ordinal);
    });

    private static IEnumerable<string> CssClassNames(string css) =>
        Regex.Matches(Regex.Replace(css, @"/\*.*?\*/", " ", RegexOptions.Singleline), @"\.((?:[A-Za-z0-9_-]|\\.)+)")
            .Select(m => Regex.Replace(m.Groups[1].Value, @"\\(.)", "$1"));

    // ---- A RadzenStack's or RadzenRow's gap ----

    private static readonly Regex GapAttribute = new(@"(?<![\w-])(Gap|RowGap)\s*=\s*", RegexOptions.Compiled);

    private static readonly Regex AllowedGap = new(@"^(0|var\(--zauber-space-\d+\)|var\(--zc-[a-z0-9-]+\))$", RegexOptions.Compiled);

    internal static IEnumerable<Offence> StackGapOffences(SourceFile file)
    {
        if (file.Kind != SourceKind.Razor)
        {
            yield break;
        }

        foreach (var tag in Tags(file.Text, "RadzenStack", "RadzenRow"))
        {
            foreach (Match gap in GapAttribute.Matches(tag.Text))
            {
                var value = ReadValue(tag.Text, gap.Index + gap.Length);
                if (!AllowedGap.IsMatch(value.Text.Trim()))
                {
                    yield return new Offence(file.Path, LineOf(file.Text, tag.Index + gap.Index), StackGap,
                        $"{gap.Groups[1].Value}=\"{value.Text}\"");
                }
            }
        }
    }

    // ---- Raw colours ----

    private static readonly Regex RawColourPattern = new(
        @"(?<![\w&#/$-])#([0-9a-fA-F]{3,4}|[0-9a-fA-F]{6}|[0-9a-fA-F]{8})(?![\w-])|\b(rgba?|hsla?|hwb|lab|lch|oklab|oklch)\(",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    internal static IEnumerable<Offence> RawColourOffences(SourceFile file) =>
        RawColourPattern.Matches(file.Text)
            .Where(m => !IsInsideHref(file.Text, m.Index))
            .Select(m => new Offence(file.Path, LineOf(file.Text, m.Index), RawColour, Excerpt(file.Text, m.Index)))
            // zauber-theme.css's token block is where the raw values are (guide §4, §5.4): its selector layer is read
            .Where(o => o.Line > file.TokenBlockLines);

    // An in-page link (href="#add") names an id, not a colour
    private static bool IsInsideHref(string text, int index) =>
        Regex.IsMatch(text[Math.Max(0, index - 8)..index], @"href\s*=\s*[""']$");

    // ---- Buttons (guide §6.1) ----

    private static readonly string[] ButtonVocabulary =
    [
        "Primary/Filled/Default",   // primary
        "Success/Filled/Default",   // publish (Save and publish only: PublishFiles)
        "Base/Outlined/Default",    // secondary
        "Base/Text/Default",        // tertiary
        "Danger/Filled/Default",    // danger in a confirm
        "Danger/Flat/Lighter",      // danger in a page header or toolbar
        "Danger/Text/Default"       // a side panel's own destructive action, at its footer's start (§6.1, types/t04-c)
    ];

    private static readonly string[] ButtonSizes = ["Medium", "Small"];

    internal static IEnumerable<Offence> ButtonOffences(SourceFile file)
    {
        if (file.Kind == SourceKind.CSharp)
        {
            // A button built in code cannot be read here: build it in markup
            foreach (Match built in Regex.Matches(file.Text, @"OpenComponent<(RadzenButton|RadzenSplitButton|IconButton|AdminStateButton)>"))
            {
                yield return new Offence(file.Path, LineOf(file.Text, built.Index), OffVocabularyButton, built.Value);
            }

            yield break;
        }

        if (file.Kind != SourceKind.Razor)
        {
            yield break;
        }

        foreach (var tag in Tags(file.Text, "RadzenButton", "RadzenSplitButton", "IconButton", "AdminStateButton"))
        {
            var problem = ButtonProblem(file.Path, tag);
            if (problem != null)
            {
                yield return new Offence(file.Path, LineOf(file.Text, tag.Index), OffVocabularyButton,
                    $"{problem}: {Regex.Replace(tag.Text, @"\s+", " ")}");
            }
        }
    }

    private static string? ButtonProblem(string path, Tag tag)
    {
        var iconButton = tag.Name == "IconButton";
        var styles = EnumValues(tag.Text, "ButtonStyle", "ButtonStyle", iconButton ? "Base" : "Primary");
        var variants = EnumValues(tag.Text, "Variant", "Variant", iconButton ? "Text" : "Filled");
        var shades = EnumValues(tag.Text, "Shade", "Shade", "Default");
        var sizes = EnumValues(tag.Text, "Size", "ButtonSize", "Medium");
        if (styles == null || variants == null || shades == null || sizes == null)
        {
            return "its role is not written out";
        }

        // Two conditionals of the same length are one choice (A or B, C or D: A/C and B/D); otherwise every pairing
        var roles = Pairs(Pairs(styles, variants), shades);
        var outside = roles.FirstOrDefault(role => !ButtonVocabulary.Contains(role));
        if (outside != null)
        {
            return $"{outside} is not a role";
        }

        // Save and publish, or the ▾ that opens its menu (named by its aria-label, R3.6)
        if (styles.Contains("Success") &&
            (!PublishFiles.Contains(path) || !Regex.IsMatch(AttributeText(tag.Text, "Text") ?? AttributeText(tag.Text, "aria-label") ?? "",
                "saveAndPublish|publish", RegexOptions.IgnoreCase)))
        {
            return "Success is only Save and publish";
        }

        if (sizes.FirstOrDefault(size => !ButtonSizes.Contains(size)) is { } size)
        {
            return $"{size} is not a size";
        }

        // An icon-only button is named for screen readers (guide §6.1, §9)
        var named = iconButton
            ? !string.IsNullOrWhiteSpace(AttributeText(tag.Text, "Label"))
            : !string.IsNullOrWhiteSpace(AttributeText(tag.Text, "Text")) || tag.HasContent ||
              !string.IsNullOrWhiteSpace(AttributeText(tag.Text, "aria-label")) ||
              !string.IsNullOrWhiteSpace(AttributeText(tag.Text, "ButtonAriaLabel"));
        return named ? null : "an icon-only button has no aria-label";
    }

    private static List<string> Pairs(List<string> first, List<string> second) =>
        first.Count == second.Count && first.Count > 1
            ? first.Zip(second, (a, b) => $"{a}/{b}").ToList()
            : (from a in first from b in second select $"{a}/{b}").ToList();

    // The enum values an attribute names (several in a conditional); its default when absent; null when it names
    // none (a variable or parameter)
    private static List<string>? EnumValues(string tag, string attribute, string enumName, string defaultValue)
    {
        var text = AttributeText(tag, attribute);
        if (text == null)
        {
            return [defaultValue];
        }

        var values = Regex.Matches(text, $@"\b{enumName}\.(?<e>\w+)").Select(m => m.Groups["e"].Value).ToList();
        return values.Count > 0 ? values : null;
    }

    private static string? AttributeText(string tag, string attribute)
    {
        var match = Regex.Match(tag, $@"(?<![\w@.-]){Regex.Escape(attribute)}\s*=\s*");
        return match.Success ? ReadValue(tag, match.Index + match.Length).Text : null;
    }

    // ---- Icons (ZA-670) ----

    private static readonly Regex LightIconStyle = new(@"\bIconStyle\.Light\b", RegexOptions.Compiled);

    internal static IEnumerable<Offence> LightIconOffences(SourceFile file) =>
        file.Kind is SourceKind.Razor or SourceKind.CSharp
            ? LightIconStyle.Matches(file.Text).Select(m => new Offence(file.Path, LineOf(file.Text, m.Index), LightIcon, Excerpt(file.Text, m.Index)))
            : [];

    // ---- Custom properties ----

    private static readonly Lazy<HashSet<string>> Tokens = new(() =>
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(RepositoryRoot(), "Docs", "ui-ux", "tokens", "tokens.json")));
        return json.RootElement.GetProperty("light").EnumerateObject().Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
    });

    private static HashSet<string> TokenNames() => Tokens.Value;

    private static readonly Regex ZauberProperty = new(@"--zauber-(?<name>[a-z0-9-]+)(?![\w-])", RegexOptions.Compiled);

    internal static IEnumerable<Offence> TokenOffences(SourceFile file, HashSet<string> tokens)
    {
        // zauber-theme.css defines the tokens (ThemeGuardTests checks them against tokens.json); every other use or
        // setting of a --zauber-* names one
        foreach (Match match in ZauberProperty.Matches(file.Text))
        {
            if (!tokens.Contains(match.Groups["name"].Value))
            {
                yield return new Offence(file.Path, LineOf(file.Text, match.Index), UnknownToken, match.Value);
            }
        }
    }

    private static readonly Regex ComponentPropertyUse = new(@"var\(\s*(?<name>--zc-[a-z0-9-]+)", RegexOptions.Compiled);

    internal static IEnumerable<Offence> ComponentPropertyOffences(SourceFile file, IReadOnlyCollection<SourceFile> files)
    {
        var uses = ComponentPropertyUse.Matches(file.Text).ToList();
        if (uses.Count == 0)
        {
            yield break;
        }

        // A component's files: X.razor, X.razor.cs, X.razor.css, X.razor.js; a shared stylesheet's: itself and the
        // admin's markup and code that sets the property inline
        var component = ComponentOf(file.Path);
        var shared = file.Kind == SourceKind.Css && component == null;
        var setters = files.Where(f => f.Path == file.Path ||
                                       (component != null && ComponentOf(f.Path) == component) ||
                                       (shared && f.Kind is SourceKind.Razor or SourceKind.CSharp))
            .Select(f => f.Text)
            .ToList();
        foreach (var use in uses)
        {
            var name = use.Groups["name"].Value;
            if (!setters.Any(text => Regex.IsMatch(text, @"(?<![\w-])" + Regex.Escape(name) + @"\s*:")))
            {
                yield return new Offence(file.Path, LineOf(file.Text, use.Index), UnsetComponentProperty, name);
            }
        }
    }

    private static string? ComponentOf(string path)
    {
        var at = path.IndexOf(".razor", StringComparison.Ordinal);
        return at > 0 ? path[..at] : null;
    }

    // ---- Reading markup and code ----

    private enum ValueForm { Quoted, Razor, Expression }

    private sealed record Value(string Text, ValueForm Form);

    /// <summary>
    /// An attribute's or assignment's value from <paramref name="start"/>: a quoted one ("…" or '…', up to the quote
    /// that closes it outside a C# expression's parentheses and brackets: Text="@L["key"]"), a Razor expression (@x, @(…), @M(…)), or C# (up to
    /// ; , or the end of the line, or a bracket it did not open).
    /// </summary>
    private static Value ReadValue(string text, int start)
    {
        if (start >= text.Length)
        {
            return new Value("", ValueForm.Expression);
        }

        var first = text[start];
        if (first is '"' or '\'')
        {
            var depth = 0;
            var end = start + 1;
            for (; end < text.Length; end++)
            {
                var c = text[end];
                if (c is '(' or '[')
                {
                    depth++;
                }
                else if (c is ')' or ']')
                {
                    depth--;
                }
                else if (c == first && depth <= 0)
                {
                    break;
                }
            }

            return new Value(text[(start + 1)..Math.Min(end, text.Length)], ValueForm.Quoted);
        }

        if (first == '@')
        {
            var end = start + 1;
            if (end < text.Length && text[end] == '(')
            {
                end = SkipParentheses(text, end);
            }
            else
            {
                while (end < text.Length && (char.IsLetterOrDigit(text[end]) || text[end] is '_' or '.'))
                {
                    end++;
                }

                while (end < text.Length && text[end] is '(' or '[')
                {
                    end = text[end] == '(' ? SkipParentheses(text, end) : text.IndexOf(']', end) + 1;
                }
            }

            return new Value(text[start..end], ValueForm.Razor);
        }

        // C#: to the end of the expression, past strings and brackets
        var nesting = 0;
        var i = start;
        for (; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '"')
            {
                i = EndOfString(text, i);
                continue;
            }

            if (c is '(' or '[' or '{')
            {
                nesting++;
            }
            else if (c is ')' or ']' or '}')
            {
                if (nesting == 0)
                {
                    break;
                }

                nesting--;
            }
            else if ((c is ';' or ',' or '\n') && nesting == 0)
            {
                break;
            }
        }

        return new Value(text[start..i], ValueForm.Expression);
    }

    // The index of the quote that closes the C# string opened at start ("…" with \ escapes, or @"…" with "")
    private static int EndOfString(string text, int start)
    {
        var verbatim = start > 0 && text[start - 1] == '@' || start > 1 && text[start - 2] == '@';
        for (var i = start + 1; i < text.Length; i++)
        {
            if (!verbatim && text[i] == '\\')
            {
                i++;
            }
            else if (text[i] == '"')
            {
                if (verbatim && i + 1 < text.Length && text[i + 1] == '"')
                {
                    i++;
                    continue;
                }

                return i;
            }
            else if (text[i] == '\n' && !verbatim)
            {
                return i;
            }
        }

        return text.Length - 1;
    }

    private static IEnumerable<string> StringLiterals(string text) =>
        Regex.Matches(text, @"""(?<s>[^""]*)""|'(?<s>[^']*)'").Select(m => m.Groups["s"].Value);

    // A quoted attribute's text with its Razor expressions (@x, @(…), @M(…)) replaced
    private static string WithoutRazorExpressions(string value, string replacement)
    {
        var result = new StringBuilder();
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] != '@')
            {
                result.Append(value[i]);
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

                while (j < value.Length && value[j] is '(' or '[')
                {
                    j = value[j] == '(' ? SkipParentheses(value, j) : Math.Max(value.IndexOf(']', j) + 1, j + 1);
                }
            }

            result.Append(replacement);
            i = j - 1;
        }

        return result.ToString();
    }

    private sealed record Tag(string Name, string Text, int Index, bool HasContent);

    /// <summary>
    /// Each start tag of these components, read to its '&gt;' outside quotes and C# parentheses (so
    /// <c>Click=@(args =&gt; X())</c> does not end it), and whether it has child content.
    /// </summary>
    private static IEnumerable<Tag> Tags(string text, params string[] names)
    {
        foreach (Match match in Regex.Matches(text, $@"<(?<name>{string.Join('|', names)})(?=[\s/>])"))
        {
            var depth = 0;
            var quoted = false;
            var end = match.Index + match.Length;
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
                    quoted = !quoted;
                }
                else if (c == '>' && depth <= 0 && !quoted)
                {
                    break;
                }
            }

            var tag = text[match.Index..Math.Min(end + 1, text.Length)];
            var selfClosing = tag.EndsWith("/>", StringComparison.Ordinal);
            var name = match.Groups["name"].Value;
            var hasContent = !selfClosing && Regex.IsMatch(text[Math.Min(end + 1, text.Length)..], $@"^\s*[^<\s]|^\s*<(?!/{name}>)");
            yield return new Tag(name, tag, match.Index, hasContent);
        }
    }

    // The source around a match, on one line, for the failure message
    private static string Excerpt(string text, int index)
    {
        var start = text.LastIndexOf('\n', Math.Max(index - 1, 0)) + 1;
        var end = text.IndexOf('\n', index);
        var line = text[start..(end < 0 ? text.Length : end)].Trim();
        return line.Length > 160 ? line[..160] + "…" : line;
    }
}
