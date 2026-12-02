using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;

namespace ZauberCMS.Components.Shared;

/// <summary>
/// A sentence of ZauberCMS's text whose names are in bold, as the content flows' panels draw them ("Choose where to move
/// <b>Careers</b>", "The copy goes in <b>Studio</b>."; mock-ups <c>workspace/c10-*</c>): the translated format string's
/// <c>{0}</c>, <c>{1}</c>… are the names, so a translation keeps its own word order.
/// </summary>
internal static partial class EmphasisedText
{
    [GeneratedRegex(@"\{(\d+)\}")]
    private static partial Regex Placeholder();

    /// <summary>The sentence <paramref name="format"/> with each <c>{n}</c> as <paramref name="names"/>[n] in bold.</summary>
    public static RenderFragment Format(string format, params string[] names) => Wrapped(format, "b", null, names);

    /// <summary>
    /// The sentence <paramref name="format"/> with its <c>{0}</c> as <paramref name="names"/>[0] in bold and the others
    /// plain: the settings panels' line bolds the property, not its type ("These settings belong to <b>Hero</b> on
    /// Article only.", <c>editor-settings/f10-*</c>).
    /// </summary>
    public static RenderFragment FormatFirst(string format, params string[] names) => Wrapped(format, "b", null, names, 1);

    /// <summary>
    /// The sentence <paramref name="format"/> with each <c>{n}</c> as <paramref name="codes"/>[n] in the code face
    /// (<c>zauber-mono</c>): an alias, a path ("Was <c>pageTitle</c>.", <c>types/t03-c</c>).
    /// </summary>
    public static RenderFragment Mono(string format, params string[] codes) => Wrapped(format, "span", "zauber-mono", codes);

    // Each placeholder its value, the first `wrapped` of them (all by default) in the element
    private static RenderFragment Wrapped(string format, string element, string? cssClass, string[] values, int wrapped = int.MaxValue) => builder =>
    {
        var at = 0;
        foreach (Match placeholder in Placeholder().Matches(format))
        {
            var index = int.Parse(placeholder.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            builder.OpenRegion(0);
            builder.AddContent(1, format[at..placeholder.Index]);
            var value = index < values.Length ? values[index] : placeholder.Value;
            if (index < wrapped)
            {
                builder.OpenElement(2, element);
                if (cssClass != null)
                {
                    builder.AddAttribute(3, "class", cssClass);
                }

                builder.AddContent(4, value);
                builder.CloseElement();
            }
            else
            {
                builder.AddContent(6, value);
            }

            builder.CloseRegion();
            at = placeholder.Index + placeholder.Length;
        }

        builder.AddContent(5, format[at..]);
    };
}
