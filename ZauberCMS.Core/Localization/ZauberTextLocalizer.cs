using System.Collections.Concurrent;
using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;

namespace ZauberCMS.Core.Localization;

/// <summary>
/// <c>IStringLocalizer&lt;ZauberText&gt;</c>: ZauberCMS's text in the current UI culture (the admin's is its user's
/// admin language, else <c>Zauber:AdminDefaultLanguage</c>), from the <see cref="ZauberTextCatalog"/>. A missing key shows as the key
/// and is logged once; a translation whose placeholders do not match its arguments shows unformatted. A sentence with
/// a count is read with <see cref="ZauberTextPluralExtensions.Plural"/>, which comes here (D170).
/// </summary>
internal sealed class ZauberTextLocalizer(ZauberTextCatalog catalog, IPluralRules pluralRules,
    ILogger<ZauberTextLocalizer> logger) : IStringLocalizer<ZauberText>, IPluralStringLocalizer
{
    // Keys are literals in code, so this stays small; the cap only bounds a plugin that builds keys from data
    private const int MaxReported = 1000;
    private readonly ConcurrentDictionary<string, bool> _reported = new(StringComparer.Ordinal);

    public LocalizedString this[string name]
    {
        get
        {
            ArgumentNullException.ThrowIfNull(name);
            var value = catalog.Find(name, CultureInfo.CurrentUICulture);
            if (value is null && FirstReport(name))
            {
                logger.LogWarning("The ZauberCMS text {Key} is not in any {Folder} resource file, so the key is shown",
                    name, ZauberText.ResourceFolder);
            }

            return new LocalizedString(name, value ?? name, resourceNotFound: value is null, ZauberText.ResourceFolder);
        }
    }

    public LocalizedString this[string name, params object[] arguments] => Format(this[name], arguments);

    /// <summary>The form of <paramref name="name"/> for <paramref name="count"/>, formatted with the count as <c>{0}</c>.</summary>
    public LocalizedString Plural(string name, decimal count, object[] arguments)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(arguments);
        var found = catalog.FindPlural(name, count, CultureInfo.CurrentUICulture, pluralRules);
        if (found is null && FirstReport(name + "|plural"))
        {
            logger.LogWarning("The ZauberCMS text {Key} has no plural form (_one, _other, …) and is not itself in " +
                              "any {Folder} resource file, so the key is shown", name, ZauberText.ResourceFolder);
        }

        var text = found is { } form
            ? new LocalizedString(form.Name, form.Value, resourceNotFound: false, ZauberText.ResourceFolder)
            : new LocalizedString(name, name, resourceNotFound: true, ZauberText.ResourceFolder);
        return Format(text, [count, .. arguments]);
    }

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) =>
        catalog.All(CultureInfo.CurrentUICulture, includeParentCultures)
            .Select(entry => new LocalizedString(entry.Key, entry.Value, resourceNotFound: false, ZauberText.ResourceFolder));

    private LocalizedString Format(LocalizedString text, object[] arguments)
    {
        try
        {
            return new LocalizedString(text.Name, string.Format(CultureInfo.CurrentCulture, text.Value, arguments),
                text.ResourceNotFound, text.SearchedLocation);
        }
        catch (FormatException)
        {
            // A translation with a placeholder the code does not pass ({2} for two arguments)
            if (FirstReport(text.Name + "|format"))
            {
                logger.LogWarning("The ZauberCMS text {Key} in {Culture} does not match its {Count} argument(s), " +
                                  "so it is shown unformatted", text.Name, CultureInfo.CurrentUICulture.Name,
                    arguments.Length);
            }

            return text;
        }
    }

    // ContainsKey takes no lock; Count takes all of them, so only a key not reported yet pays for it (ZA-302)
    private bool FirstReport(string id) =>
        !_reported.ContainsKey(id) && _reported.Count < MaxReported && _reported.TryAdd(id, true);
}
