using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Resources;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace ZauberCMS.Core.Localization;

/// <summary>
/// Where ZauberCMS's text comes from: one table of keys per culture from each layer, looked up most specific
/// culture first and, at each culture, in layer order (Roadmap D90). Each table is read once and kept, so what a
/// read warns about is logged once per start.
/// </summary>
internal sealed partial class ZauberTextCatalog
{
    private readonly IReadOnlyList<IZauberTextLayer> _layers;
    private readonly ConcurrentDictionary<(int Layer, string Culture), Lazy<IReadOnlyDictionary<string, string>>> _tables = new();

    /// <param name="layers">The sources of text, the one that wins first.</param>
    public ZauberTextCatalog(IReadOnlyList<IZauberTextLayer> layers)
    {
        _layers = layers;
    }

    /// <summary>
    /// The layers of a site: the site and plugin assemblies in the order they are scanned (the site's entry
    /// assembly first, then the ones passed to <c>AddZauberCms</c>), then ZauberCMS's own, whose English is the base.
    /// </summary>
    /// <param name="pluralRules">The site's rules, whose categories a file's plural forms are checked against
    /// (D190); CLDR's when not given.</param>
    public static ZauberTextCatalog FromAssemblies(IEnumerable<Assembly> scannedAssemblies,
        IEnumerable<Assembly> zauberAssemblies, ILoggerFactory loggerFactory, IPluralRules? pluralRules = null)
    {
        var logger = loggerFactory.CreateLogger<ZauberTextCatalog>();
        var rules = pluralRules ?? CldrPluralRules.Shared;
        var own = zauberAssemblies.Distinct().ToList();
        var layers = scannedAssemblies.Distinct()
            .Where(a => !own.Contains(a))
            .Concat(own)
            .Select(IZauberTextLayer (a) => new AssemblyTextLayer(a, logger, rules))
            .ToList();
        return new ZauberTextCatalog(layers);
    }

    /// <summary>The text of <paramref name="key"/> in <paramref name="culture"/>, or null when no layer has it.</summary>
    public string? Find(string key, CultureInfo culture)
    {
        foreach (var step in CultureChain(culture))
        {
            for (var layer = 0; layer < _layers.Count; layer++)
            {
                if (Table(layer, step).TryGetValue(key, out var value))
                {
                    return value;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// The form of <paramref name="key"/> that <paramref name="count"/> takes, with the key it was found under, or
    /// null when no layer has one (D170). At each culture, most specific first, the forms of
    /// <see cref="PluralForms.Names"/> for the category <paramref name="rules"/> give that culture's language, then the
    /// key itself, each in layer order, so a site's form replaces that form only and a translation's <c>_other</c>
    /// wins over the English <c>_one</c>. The files with no culture are English (ZauberCMS's neutral language):
    /// English's rule chooses there.
    /// </summary>
    public (string Name, string Value)? FindPlural(string key, decimal count, CultureInfo culture, IPluralRules rules)
    {
        foreach (var step in CultureChain(culture))
        {
            var category = rules.GetCategory(step.Name.Length == 0 ? NeutralLanguage : step, count);
            foreach (var name in PluralForms.Names(key, category).Append(key))
            {
                for (var layer = 0; layer < _layers.Count; layer++)
                {
                    if (Table(layer, step).TryGetValue(name, out var value))
                    {
                        return (name, value);
                    }
                }
            }
        }

        return null;
    }

    /// <summary>The language of the files with no culture: ZauberCMS's text is English (<c>NeutralLanguage</c>).</summary>
    internal static readonly CultureInfo NeutralLanguage = CultureInfo.GetCultureInfo("en");

    /// <summary>
    /// Every key with the text it shows in <paramref name="culture"/>; with <paramref name="includeParentCultures"/>
    /// false, only the keys translated into that culture itself.
    /// </summary>
    public IReadOnlyDictionary<string, string> All(CultureInfo culture, bool includeParentCultures)
    {
        var all = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var step in includeParentCultures ? CultureChain(culture) : [culture])
        {
            for (var layer = 0; layer < _layers.Count; layer++)
            {
                foreach (var (key, value) in Table(layer, step))
                {
                    all.TryAdd(key, value);
                }
            }
        }

        return all;
    }

    // fr-CA, fr, then the neutral files (the invariant culture)
    private static IEnumerable<CultureInfo> CultureChain(CultureInfo culture)
    {
        for (var step = culture; ; step = step.Parent)
        {
            yield return step;
            if (step.Name.Length == 0)
            {
                yield break;
            }
        }
    }

    // Lazy: two first lookups at once still read the table once, so its warnings are logged once (D190)
    private IReadOnlyDictionary<string, string> Table(int layer, CultureInfo culture) =>
        _tables.GetOrAdd((layer, culture.Name), static (key, state) => new Lazy<IReadOnlyDictionary<string, string>>(
            () => state.Layers[key.Layer].Load(state.Culture)), (Layers: _layers, Culture: culture)).Value;
}

/// <summary>A source of ZauberCMS text: the keys it has for one culture (the invariant culture: its neutral files).</summary>
internal interface IZauberTextLayer
{
    IReadOnlyDictionary<string, string> Load(CultureInfo culture);
}

/// <summary>
/// The <c>.resx</c> files of one assembly in a <see cref="ZauberText.ResourceFolder"/> folder: the neutral ones
/// in the assembly itself, a culture's in its satellite assembly (<c>fr/MySite.resources.dll</c>). A plural form of a
/// category the language does not have is read and logged as never shown (D190).
/// </summary>
internal sealed partial class AssemblyTextLayer(Assembly assembly, ILogger logger, IPluralRules pluralRules) : IZauberTextLayer
{
    private static readonly IReadOnlyDictionary<string, string> Empty = new Dictionary<string, string>();
    private const string Folder = ZauberText.ResourceFolder + ".";

    public IReadOnlyDictionary<string, string> Load(CultureInfo culture)
    {
        if (assembly.IsDynamic)
        {
            return Empty;
        }

        var source = assembly;
        if (culture.Name.Length != 0)
        {
            try
            {
                source = assembly.GetSatelliteAssembly(culture);
            }
            catch (FileNotFoundException)
            {
                return Empty;
            }
            catch (FileLoadException ex)
            {
                logger.LogWarning(ex, "The {Culture} resources of {Assembly} could not be loaded, so its ZauberCMS " +
                                      "text in that language is not used", culture.Name, assembly.GetName().Name);
                return Empty;
            }
        }

        // MySite.Resources.ZauberText.General.resources, MySite.Resources.ZauberText.General.fr.resources
        var suffix = culture.Name.Length == 0 ? ".resources" : "." + culture.Name + ".resources";
        var table = new Dictionary<string, string>(StringComparer.Ordinal);
        var forms = new FormCheck(culture, pluralRules, logger);
        foreach (var name in source.GetManifestResourceNames())
        {
            if (!name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) ||
                !(name.StartsWith(Folder, StringComparison.Ordinal) || name.Contains("." + Folder, StringComparison.Ordinal)))
            {
                continue;
            }

            // General.dk.resx: the SDK puts a file named for a culture .NET does not know ("dk", where Danish is
            // "da") in the assembly itself, not in a satellite, so it would be read here as a file with no
            // culture and replace the English in every language (ZA-300)
            if (culture.Name.Length == 0 && UnknownCulture(name) is { } unknown)
            {
                logger.LogWarning("The text file {Resource} of {Assembly} is named for the culture {Culture}, which " +
                                  ".NET does not know, so it is not used. Name it with a culture .NET knows " +
                                  "(General.da.resx, not General.dk.resx)", name, assembly.GetName().Name, unknown);
                continue;
            }

            using var stream = source.GetManifestResourceStream(name);
            if (stream is null)
            {
                continue;
            }

            using var reader = new ResourceReader(stream);
            var entries = reader.GetEnumerator();
            while (entries.MoveNext())
            {
                if (entries.Key is not string key || StringValue(entries) is not { } value)
                {
                    continue;
                }

                if (!table.TryAdd(key, value))
                {
                    logger.LogWarning("The text {Key} is in more than one {Folder} file of {Assembly} ({Culture}); " +
                                      "the first one read is used", key, ZauberText.ResourceFolder,
                        assembly.GetName().Name, culture.Name.Length == 0 ? "neutral" : culture.Name);
                }
                else if (forms.NeverShown(key) is { } form)
                {
                    // ContextMenus.fr.resx with …_few: French has no few, so Plural never chooses it (ZP-032)
                    logger.LogWarning("The plural form {Key} in {Resource} of {Assembly} is never shown: {Culture} has " +
                                      "no {Form} form (its forms are {Forms}). Write the forms of the language's " +
                                      "plural rules (Docs/AdminUI.md, \"Plural forms\")", key, name,
                        assembly.GetName().Name, forms.Language, PluralForms.Suffix(form), forms.Names);
                }
            }
        }

        return table;
    }

    // The categories a culture's language has, asked of the rules at the first form read (D190). The files with no
    // culture are English, as Plural reads them (D170). Nothing is asked when no warning would be written
    private sealed class FormCheck(CultureInfo culture, IPluralRules rules, ILogger logger)
    {
        private readonly bool _enabled = logger.IsEnabled(LogLevel.Warning);
        private readonly CultureInfo _language = culture.Name.Length == 0 ? ZauberTextCatalog.NeutralLanguage : culture;
        private IReadOnlyCollection<PluralCategory>? _categories;

        public string Language => culture.Name.Length == 0 ? "English (the files with no culture)" : culture.Name;

        public string Names => string.Join(", ", (_categories ?? []).Select(PluralForms.Suffix));

        public PluralCategory? NeverShown(string key)
        {
            if (!_enabled || PluralForms.FormOf(key) is not { } form || form == PluralCategory.Other)
            {
                return null;
            }

            _categories ??= Categories();
            return _categories.Contains(form) ? null : form;
        }

        // A site's rules that fail here must not stop the text being read: the check is a help, not a gate
        private IReadOnlyCollection<PluralCategory> Categories()
        {
            try
            {
                return rules.GetCategories(_language) ?? Enum.GetValues<PluralCategory>();
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "{Rules}.GetCategories failed for {Culture}, so its text files' plural forms " +
                                      "are not checked", rules.GetType().Name, _language.Name);
                return Enum.GetValues<PluralCategory>();
            }
        }
    }

    // MySite.ZauberText.General.dk.resources → "dk"; MySite.ZauberText.General.resources → null. An area is a
    // file name that starts with a capital (D91), so a last part like a culture tag is the file's culture.
    private static string? UnknownCulture(string resourceName)
    {
        var folder = resourceName.StartsWith(Folder, StringComparison.Ordinal)
            ? Folder.Length
            : resourceName.IndexOf("." + Folder, StringComparison.Ordinal) + Folder.Length + 1;
        var file = resourceName[folder..^".resources".Length];
        var dot = file.LastIndexOf('.');
        return dot > 0 && CultureTag().IsMatch(file[(dot + 1)..]) ? file[(dot + 1)..] : null;
    }

    [GeneratedRegex("^[a-z]{2,3}(?:-[A-Za-z0-9]{1,8})*$")]
    private static partial Regex CultureTag();

    // A resource that is not a string (an image in a text file) is not text: skip it
    private static string? StringValue(IDictionaryEnumerator entries)
    {
        try
        {
            return entries.Value as string;
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }
}
