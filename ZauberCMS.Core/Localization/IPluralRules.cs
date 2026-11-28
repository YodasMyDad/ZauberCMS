using System.Globalization;

namespace ZauberCMS.Core.Localization;

/// <summary>
/// The plural rules ZauberCMS's text uses to choose a sentence's form for a count
/// (<see cref="ZauberTextPluralExtensions.Plural"/>, Roadmap D171). The default, <see cref="CldrPluralRules"/>, is
/// the Unicode CLDR's cardinal rules for every language CLDR has. A site that needs other rules registers its own as a
/// singleton after <c>AddZauberCms</c> (registered before, ZauberCMS's is not added); to change one language and keep
/// the rest, ask a <c>new CldrPluralRules()</c> for the others.
/// </summary>
public interface IPluralRules
{
    /// <summary>
    /// The category <paramref name="number"/> takes in <paramref name="culture"/>'s language. The number is read as
    /// written: <c>1.0m</c> has one visible decimal, so in English it is <see cref="PluralCategory.Other"/>, as
    /// "1.0 items". A culture the rules do not know takes the rules of its parent, then
    /// <see cref="PluralCategory.Other"/>.
    /// </summary>
    PluralCategory GetCategory(CultureInfo culture, decimal number);
}
