using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ZauberCMS.Core.Content.Services;

/// <summary>
/// Plain text for block labels (Docs/BlockListEditor.md "Block labels"): what <see cref="BlockLabelService"/> shows for
/// a value whose editor has no <see cref="Interfaces.IBlockLabelValueFormatter"/>, and helpers a formatter of a site's
/// or plugin's own can use. A label is always shown as text, never as markup.
/// </summary>
public static partial class BlockLabelText
{
    /// <summary>The longest label, in characters before the "…" that a longer one is cut at a word and ends with.</summary>
    public const int MaxLength = 150;

    /// <summary>
    /// The text of <paramref name="value"/>: HTML tags removed (a script's or style's content too; a "&lt;" that does not
    /// start a tag, as in "x &lt; 5", is kept), entities decoded, then <see cref="Normalise"/>d. Empty for null.
    /// </summary>
    public static string PlainText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;

        var text = value;
        if (text.Contains('<'))
        {
            text = ScriptOrStyle().Replace(text, " ");
            text = Tag().Replace(text, " ");
        }

        if (text.Contains('&'))
        {
            text = WebUtility.HtmlDecode(text);
        }

        return Normalise(text);
    }

    /// <summary>
    /// The text of a value whose editor has no formatter: a JSON list's words (its texts, numbers and true/false)
    /// joined with ", ", leaving out ids and anything nested; nothing for a JSON object or an id; any other value's
    /// <see cref="PlainText"/>.
    /// </summary>
    public static string FromValue(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;

        var trimmed = value.Trim();
        if (Guid.TryParse(trimmed, out _)) return string.Empty;
        if (trimmed[0] is not ('[' or '{')) return PlainText(trimmed);

        try
        {
            using var document = JsonDocument.Parse(trimmed);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Array) return string.Empty;

            var words = new List<string>();
            foreach (var element in root.EnumerateArray())
            {
                var word = element.ValueKind switch
                {
                    JsonValueKind.String when !Guid.TryParse(element.GetString(), out _) => PlainText(element.GetString()),
                    JsonValueKind.Number => element.GetRawText(),
                    JsonValueKind.True or JsonValueKind.False => element.GetRawText(),
                    _ => string.Empty
                };

                if (word.Length > 0) words.Add(word);
            }

            return Normalise(string.Join(", ", words));
        }
        catch (JsonException)
        {
            // Text that only starts like JSON ("[draft] Title")
            return PlainText(trimmed);
        }
    }

    /// <summary>
    /// <paramref name="text"/> with control characters and runs of white space made one space, invisible formatting
    /// characters removed (the zero-width joiners kept), trimmed, and cut to <paramref name="maxLength"/> characters at
    /// a word where it can be, followed by "…".
    /// </summary>
    public static string Normalise(string? text, int maxLength = MaxLength)
    {
        if (string.IsNullOrWhiteSpace(text) || maxLength <= 0) return string.Empty;

        var builder = new StringBuilder(Math.Min(text.Length, maxLength + 1));
        var space = false;
        foreach (var c in text)
        {
            // A zero-width space is a break between words; the joiners join letters and emoji (Persian, Hindi)
            if (char.IsWhiteSpace(c) || char.IsControl(c) || c == '\u200B')
            {
                space = builder.Length > 0;
                continue;
            }

            // Other invisible characters (a soft hyphen, direction controls, a byte-order mark) are dropped
            if (c is not ('\u200C' or '\u200D') && CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.Format)
            {
                continue;
            }

            if (space)
            {
                builder.Append(' ');
                space = false;
            }

            builder.Append(c);
            if (builder.Length > maxLength) break;
        }

        if (builder.Length <= maxLength) return builder.ToString();

        // Cut at the last space before the limit when there is one in its second half, else at the limit itself
        var cut = builder.ToString(0, maxLength);
        var lastSpace = cut.LastIndexOf(' ');
        if (lastSpace > maxLength / 2) cut = cut[..lastSpace];
        if (char.IsHighSurrogate(cut[^1])) cut = cut[..^1];
        return cut.TrimEnd(' ', ',', ';', ':', '.', '-') + "…";
    }

    [GeneratedRegex(@"<(script|style)\b[^>]*>.*?</\1\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant, 1000)]
    private static partial Regex ScriptOrStyle();

    // A tag, a closing tag, a comment or a declaration: "<" followed by a letter, "/", "!" or "?"
    [GeneratedRegex(@"<[A-Za-z/!?][^>]*>", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex Tag();
}
