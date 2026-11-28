namespace ZauberCMS.Core.Localization;

/// <summary>
/// The plural categories of the Unicode CLDR: which form of a sentence a number takes in a language. English has
/// <see cref="One"/> (1) and <see cref="Other"/> (0, 2, 3, …); Polish has <see cref="One"/>, <see cref="Few"/>
/// (2–4, 22–24, …), <see cref="Many"/> (0, 5–21, 25–31, …) and <see cref="Other"/> (fractions); Arabic uses all six.
/// A text's form is the key with the category's name in lower case after an underscore
/// (<c>contextMenus_recycleBinItemsDeleted_few</c>), read with <see cref="ZauberTextPluralExtensions.Plural"/>
/// (Roadmap D170, Docs/AdminUI.md "Localisation").
/// </summary>
public enum PluralCategory
{
    /// <summary><c>_zero</c>: 0 in Arabic and Welsh; 0, 10–20, 30, 40, … in Latvian. English has no zero form.</summary>
    Zero,

    /// <summary><c>_one</c>: 1 in English and German; 0 and 1 in French; 1, 21, 31, … in Russian.</summary>
    One,

    /// <summary><c>_two</c>: 2 in Arabic, Hebrew and Welsh.</summary>
    Two,

    /// <summary><c>_few</c>: 2–4, 22–24, 32–34, … in Polish and Russian; 2–4 in Czech; 3–10, 103–110, … in Arabic.</summary>
    Few,

    /// <summary>
    /// <c>_many</c>: 0, 5–21, 25–31, … in Polish; 0, 5–20, 25–30, … in Russian; 11–99, 111–199, … in Arabic; a
    /// million in French.
    /// </summary>
    Many,

    /// <summary><c>_other</c>: every number no other category takes; every number in Japanese or Chinese.</summary>
    Other
}
