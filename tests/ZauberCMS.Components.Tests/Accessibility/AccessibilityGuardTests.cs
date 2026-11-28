using System.Text.RegularExpressions;

namespace ZauberCMS.Components.Tests.Accessibility;

/// <summary>
/// Roadmap D151, D153 (ZA-128): the admin's markup keeps two rules a screen-reader or keyboard user depends on, in
/// every .razor file ZauberCMS ships. A button that shows only an icon has a name (Radzen hides its icons from screen
/// readers, so without one it has none), and nothing that only a mouse can use is made clickable: a click handler sits
/// on a button or a link, which the keyboard reaches. Docs/AdminUI.md "Accessibility".
/// </summary>
public class AccessibilityGuardTests
{
    private static readonly string[] ShippedFolders = ["ZauberCMS.Components", "ZauberCMS.Core", "ZauberCMS", "ZauberCMS.Routing"];

    /// <summary>
    /// Mouse helpers that may keep a click handler on a plain element, each with the keyboard's way to do the same.
    /// </summary>
    private static readonly string[] AllowedClickable =
    [
        // The overlay behind a side panel: a click on it closes the panel; the keyboard has Escape and the close button
        "ZauberCMS.Components/Modal/BlazoredModalInstance.razor: div",
        // A drop zone between blocks for dragging and clicking; the keyboard adds blocks at the end with the "Add"
        // button (inserting between blocks and moving them by keyboard: ZA-318, Phase 12)
        "ZauberCMS.Components/Editors/Components/BlockListDropZone.razor: div",
    ];

    [Fact]
    public void Every_icon_only_button_has_a_name()
    {
        var unnamed = new List<string>();
        foreach (var (path, text) in RazorFiles())
        {
            foreach (var tag in Tags(text, "RadzenButton", "RadzenSplitButton", "RadzenToggleButton", "button"))
            {
                if (HasName(tag.Attributes))
                {
                    continue;
                }

                if (tag.Name == "button")
                {
                    if (!HasVisibleText(tag.Content))
                    {
                        unnamed.Add($"{path}:{tag.Line} <button>");
                    }

                    continue;
                }

                var hasText = Regex.IsMatch(tag.Attributes, @"(^|\s)Text\s*=") || HasVisibleText(tag.Content);
                if (!hasText)
                {
                    unnamed.Add($"{path}:{tag.Line} <{tag.Name}>");
                }
            }
        }

        Assert.True(unnamed.Count == 0,
            "These buttons show only an icon and have no name: use <IconButton Icon=\"…\" Label=\"@L[\"…\"]\"/>, or give " +
            "them Text or aria-label (Docs/AdminUI.md \"Accessibility\"):\n" + string.Join("\n", unnamed));
    }

    [Fact]
    public void Nothing_but_a_button_or_a_link_has_a_click_handler()
    {
        var clickable = new List<string>();
        foreach (var (path, text) in RazorFiles())
        {
            foreach (var tag in Tags(text, "div", "span", "li", "td", "tr", "i", "img", "p", "label", "section", "a",
                         "RadzenStack", "RadzenRow", "RadzenColumn", "RadzenCard", "RadzenIcon", "RadzenImage",
                         "RadzenText", "RadzenBadge"))
            {
                // A link without an address is not reached with Tab either
                if (!Regex.IsMatch(tag.Attributes, @"@onclick\s*=") ||
                    (tag.Name == "a" && Regex.IsMatch(tag.Attributes, @"(^|\s)href\s*=")) ||
                    AllowedClickable.Contains($"{path}: {tag.Name}"))
                {
                    continue;
                }

                clickable.Add($"{path}:{tag.Line} <{tag.Name} @onclick>");
            }
        }

        Assert.True(clickable.Count == 0,
            "These have a click handler the keyboard cannot reach: make them a <button type=\"button\"> (class " +
            "zauber-plain-button keeps the look) or an <a href> (Docs/AdminUI.md \"Accessibility\"):\n" +
            string.Join("\n", clickable));
    }

    [Fact]
    public void The_guard_finds_an_unnamed_icon_button_and_a_clickable_div()
    {
        // The rules above pass only if they can fail: the parser reads tags whose attributes hold lambdas and quotes
        const string markup = """
                              <RadzenButton Icon="add" Click="@(() => Add("x"))" />
                              <RadzenButton Icon="add" Text="@L["general_add"]" Click="@(() => Add())" />
                              <RadzenButton Icon="add" aria-label="@L["general_add"]" />
                              <RadzenButton Click="@Save">@L["general_save"]</RadzenButton>
                              <button type="button" @onclick="Close"><span class="rzi">close</span></button>
                              <div class="x" @onclick="@(() => Pick(1))">text</div>
                              """;
        var buttons = Tags(markup, "RadzenButton", "button").ToList();
        Assert.Equal(5, buttons.Count);
        Assert.Equal([false, true, true, true, false], buttons.Select(b =>
            HasName(b.Attributes) || Regex.IsMatch(b.Attributes, @"(^|\s)Text\s*=") ||
            (b.Name != "button" && HasVisibleText(b.Content))).ToArray());
        Assert.False(HasVisibleText(buttons[4].Content));
        Assert.Single(Tags(markup, "div"), d => Regex.IsMatch(d.Attributes, @"@onclick\s*="));
    }

    private static bool HasName(string attributes) =>
        Regex.IsMatch(attributes, @"(^|\s)(aria-label|aria-labelledby|AriaLabel|ButtonAriaLabel)\s*=", RegexOptions.IgnoreCase);

    /// <summary>Text a person sees: what is left once tags, comments and Material icon spans are removed.</summary>
    private static bool HasVisibleText(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return false;
        }

        var text = Regex.Replace(content, @"@\*.*?\*@", "", RegexOptions.Singleline);
        // An icon's ligature (<i class="rzi">close</i>, <RadzenIcon …/>) is hidden from screen readers
        text = Regex.Replace(text, @"<(i|span)[^>]*class=""[^""]*(rzi|material-icons)[^""]*""[^>]*>.*?</\1>", "",
            RegexOptions.Singleline);
        text = Regex.Replace(text, @"<RadzenIcon\b[^>]*/>", "");
        text = Regex.Replace(text, @"<[^>]+>", "");
        text = text.Replace("&times;", "").Replace("×", "").Replace("🗙", "");
        return !string.IsNullOrWhiteSpace(text);
    }

    private sealed record Tag(string Name, string Attributes, string? Content, int Line);

    /// <summary>The start tags of the given elements, their attributes, and for a non-empty one its content.</summary>
    private static IEnumerable<Tag> Tags(string text, params string[] names)
    {
        var start = new Regex(@"<(" + string.Join("|", names.Select(Regex.Escape)) + @")(?=[\s/>])");
        foreach (Match match in start.Matches(text))
        {
            var end = TagEnd(text, match.Index + match.Length);
            var attributes = text[(match.Index + match.Length)..end];
            var selfClosing = attributes.TrimEnd().EndsWith('/');
            string? content = null;
            if (!selfClosing)
            {
                var close = text.IndexOf($"</{match.Groups[1].Value}>", end, StringComparison.Ordinal);
                content = close > end ? text[(end + 1)..close] : null;
            }

            var line = text.AsSpan(0, match.Index).Count('\n') + 1;
            yield return new Tag(match.Groups[1].Value, attributes, content, line);
        }
    }

    /// <summary>Where a start tag ends: its '>' outside quotes and outside C# parentheses (lambdas hold '=>').</summary>
    private static int TagEnd(string text, int index)
    {
        var depth = 0;
        var quoted = false;
        for (var i = index; i < text.Length; i++)
        {
            switch (text[i])
            {
                case '(':
                    depth++;
                    break;
                case ')':
                    depth--;
                    break;
                case '"' when depth == 0:
                    quoted = !quoted;
                    break;
                case '>' when depth <= 0 && !quoted:
                    return i;
            }
        }

        return text.Length - 1;
    }

    private static IEnumerable<(string Path, string Text)> RazorFiles()
    {
        var root = RepositoryRoot();
        foreach (var folder in ShippedFolders)
        {
            foreach (var file in Directory.EnumerateFiles(Path.Combine(root, folder), "*.razor", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
                if (relative.Contains("/bin/") || relative.Contains("/obj/"))
                {
                    continue;
                }

                // Razor comments hold examples and old markup, not what is rendered
                var text = Regex.Replace(File.ReadAllText(file), @"@\*.*?\*@", m => new string('\n', m.Value.Count(c => c == '\n')),
                    RegexOptions.Singleline);
                yield return (relative, text);
            }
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
