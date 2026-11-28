using Microsoft.Extensions.Localization;

namespace ZauberCMS.Core.Localization;

/// <summary>
/// A localiser that chooses a sentence's plural form itself (Roadmap D170). ZauberCMS's own
/// <c>IStringLocalizer&lt;ZauberText&gt;</c> does: through the layers of D90, by the registered
/// <see cref="IPluralRules"/>. A site that registers a localiser of its own (texts kept in a database) or wraps
/// ZauberCMS's implements it to choose the forms its own way, or to pass the call on to the one it wraps;
/// <see cref="ZauberTextPluralExtensions.Plural"/> calls it. A localiser without it gets the forms read through its
/// indexer, by CLDR's rules.
/// </summary>
public interface IPluralStringLocalizer
{
    /// <summary>
    /// The form of <paramref name="name"/> that <paramref name="count"/> takes in the current UI culture's language,
    /// formatted with the count as <c>{0}</c> and <paramref name="arguments"/> from <c>{1}</c>; the name itself, not
    /// found, when there is no text.
    /// </summary>
    LocalizedString Plural(string name, decimal count, object[] arguments);
}
