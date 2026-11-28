using System.Globalization;
using System.Xml.Linq;

namespace ZauberCMS.Core.Localization;

/// <summary>
/// The Unicode CLDR's cardinal plural rules (<c>plurals.xml</c>, CLDR 49, every language CLDR has), ZauberCMS's
/// default <see cref="IPluralRules"/> (Roadmap D171). The file ships in this assembly as Unicode published it, under
/// the Unicode License v3 (<c>Localization/Cldr/LICENSE-Unicode.txt</c> in ZauberCMS's source), and is read once, when
/// first needed (a count, or a text file with plural forms to check, D190). A culture is looked up by its name, then
/// its parents' (<c>pt-BR</c>, then <c>pt</c>); one CLDR does not have takes <see cref="PluralCategory.Other"/>, as
/// CLDR's root does.
/// </summary>
public sealed class CldrPluralRules : IPluralRules
{
    internal const string ResourceName = "ZauberCMS.Core.Localization.Cldr.plurals.xml";

    private static readonly Lazy<IReadOnlyDictionary<string, CldrPluralRuleSet>> Rules = new(Load);

    /// <summary>One instance for code without DI (the rules hold no state).</summary>
    internal static readonly CldrPluralRules Shared = new();

    /// <inheritdoc />
    public PluralCategory GetCategory(CultureInfo culture, decimal number)
    {
        ArgumentNullException.ThrowIfNull(culture);
        return RuleSet(culture)?.Select(number) ?? PluralCategory.Other;
    }

    /// <inheritdoc />
    public IReadOnlyCollection<PluralCategory> GetCategories(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        return Categories(culture);
    }

    /// <summary>The categories <paramref name="culture"/>'s language has, <see cref="PluralCategory.Other"/> last.</summary>
    internal static IReadOnlyList<PluralCategory> Categories(CultureInfo culture) =>
        RuleSet(culture)?.Categories ?? [PluralCategory.Other];

    // pt-PT is pt_PT in CLDR; zh-Hans-CN finds zh through its parents
    private static CldrPluralRuleSet? RuleSet(CultureInfo culture)
    {
        for (var step = culture; step.Name.Length != 0; step = step.Parent)
        {
            if (Rules.Value.TryGetValue(step.Name.Replace('-', '_'), out var rules))
            {
                return rules;
            }
        }

        return null;
    }

    private static IReadOnlyDictionary<string, CldrPluralRuleSet> Load()
    {
        using var stream = typeof(CldrPluralRules).Assembly.GetManifestResourceStream(ResourceName)
                           ?? throw new InvalidOperationException($"The resource {ResourceName} is not in ZauberCMS.Core.");
        return Parse(XDocument.Load(stream));
    }

    /// <summary>The rule sets of a CLDR <c>plurals.xml</c> by locale (<c>pt_PT</c>, ignoring case), cardinal only.</summary>
    internal static IReadOnlyDictionary<string, CldrPluralRuleSet> Parse(XDocument document)
    {
        var sets = new Dictionary<string, CldrPluralRuleSet>(StringComparer.OrdinalIgnoreCase);
        var cardinal = document.Root?.Elements("plurals")
            .Where(p => (string?)p.Attribute("type") is null or "cardinal") ?? [];
        foreach (var group in cardinal.Elements("pluralRules"))
        {
            var rules = new CldrPluralRuleSet(group.Elements("pluralRule")
                .Select(r => (Category: ParseCategory((string?)r.Attribute("count") ?? string.Empty), Text: r.Value))
                .Where(r => r.Category != PluralCategory.Other)
                .Select(r => (r.Category, CldrPluralCondition.Parse(r.Text)))
                .ToList());
            foreach (var locale in ((string?)group.Attribute("locales") ?? string.Empty)
                     .Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                sets[locale] = rules;
            }
        }

        return sets;
    }

    internal static PluralCategory ParseCategory(string name) => name switch
    {
        "zero" => PluralCategory.Zero,
        "one" => PluralCategory.One,
        "two" => PluralCategory.Two,
        "few" => PluralCategory.Few,
        "many" => PluralCategory.Many,
        "other" => PluralCategory.Other,
        _ => throw new FormatException($"'{name}' is not a CLDR plural category")
    };
}
