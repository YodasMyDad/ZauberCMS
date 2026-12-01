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
    public static RenderFragment Format(string format, params string[] names) => builder =>
    {
        var at = 0;
        foreach (Match placeholder in Placeholder().Matches(format))
        {
            var index = int.Parse(placeholder.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            builder.OpenRegion(0);
            builder.AddContent(1, format[at..placeholder.Index]);
            builder.OpenElement(2, "b");
            builder.AddContent(3, index < names.Length ? names[index] : placeholder.Value);
            builder.CloseElement();
            builder.CloseRegion();
            at = placeholder.Index + placeholder.Length;
        }

        builder.AddContent(4, format[at..]);
    };
}
