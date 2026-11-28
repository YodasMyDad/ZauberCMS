using System.Globalization;
using Microsoft.Extensions.Localization;

namespace ZauberCMS.Core.Localization;

/// <summary>
/// A sentence with a count in ZauberCMS's text (Roadmap D170, Docs/AdminUI.md "Localisation"):
/// <c>L.Plural("contextMenus_recycleBinItemsDeleted", count)</c>.
/// </summary>
public static class ZauberTextPluralExtensions
{
    /// <summary>
    /// The form of the sentence <paramref name="name"/> that <paramref name="count"/> takes in the current UI
    /// culture's language, formatted with the count as <c>{0}</c> and <paramref name="arguments"/> as <c>{1}</c>,
    /// <c>{2}</c>, … The forms are keys with the category after an underscore (<c>name_one</c>, <c>name_few</c>,
    /// <c>name_other</c>; <see cref="PluralCategory"/>), chosen by the <see cref="IPluralRules"/> (CLDR's by
    /// default). For each culture, most specific first: the form of the count's category, then <c>name_other</c>,
    /// then <paramref name="name"/> itself; the files with no culture are English, so their form is chosen by
    /// English's rule. A form a site or plugin writes replaces that form only. A localiser that implements
    /// <see cref="IPluralStringLocalizer"/> chooses the form itself; with any other, the forms are read through its
    /// indexer, chosen by CLDR's rules for the current UI culture.
    /// </summary>
    /// <param name="localizer">ZauberCMS's text, <c>IStringLocalizer&lt;ZauberText&gt;</c> (<c>L</c> in a component).</param>
    /// <param name="name">The sentence's key without a form (<c>contextMenus_recycleBinItemsDeleted</c>), a literal.</param>
    /// <param name="count">The number that chooses the form; <c>{0}</c> in every form.</param>
    /// <param name="arguments">The sentence's other placeholders, from <c>{1}</c>.</param>
    public static LocalizedString Plural(this IStringLocalizer localizer, string name, decimal count,
        params object[] arguments)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(arguments);
        if (localizer is IPluralStringLocalizer plural)
        {
            return plural.Plural(name, count, arguments);
        }

        object[] all = [count, .. arguments];
        var category = CldrPluralRules.Shared.GetCategory(CultureInfo.CurrentUICulture, count);
        foreach (var form in PluralForms.Names(name, category))
        {
            var text = localizer[form, all];
            if (!text.ResourceNotFound)
            {
                return text;
            }
        }

        return localizer[name, all];
    }
}

/// <summary>The keys a count reads, in order (D170).</summary>
internal static class PluralForms
{
    /// <summary>The forms, the one that wins first: the category's, then <c>_other</c> (the key itself comes last).</summary>
    public static IEnumerable<string> Names(string name, PluralCategory category)
    {
        yield return name + Suffix(category);
        if (category != PluralCategory.Other)
        {
            yield return name + "_other";
        }
    }

    /// <summary>The category of a form's key (<c>name_few</c>: few), null for a key that is not a form.</summary>
    public static PluralCategory? FormOf(string key)
    {
        var underscore = key.LastIndexOf('_');
        return underscore <= 0
            ? null
            : key.AsSpan(underscore) switch
            {
                "_zero" => PluralCategory.Zero,
                "_one" => PluralCategory.One,
                "_two" => PluralCategory.Two,
                "_few" => PluralCategory.Few,
                "_many" => PluralCategory.Many,
                "_other" => PluralCategory.Other,
                _ => null
            };
    }

    public static string Suffix(PluralCategory category) => category switch
    {
        PluralCategory.Zero => "_zero",
        PluralCategory.One => "_one",
        PluralCategory.Two => "_two",
        PluralCategory.Few => "_few",
        PluralCategory.Many => "_many",
        _ => "_other"
    };
}
