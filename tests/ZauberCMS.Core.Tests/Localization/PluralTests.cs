using System.Globalization;
using System.Reflection;
using System.Xml.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ZauberCMS.Components.Editors;
using ZauberCMS.Core.Localization;

namespace ZauberCMS.Core.Tests.Localization;

/// <summary>
/// Roadmap Phase 10j (ZP-030, D170, D171): a sentence with a count has a form per plural category of the language
/// (<c>key_one</c>, <c>key_few</c>, …), chosen by the Unicode CLDR's rules, looked up through the layers of D90
/// (a site's form replaces that form only) and falling back to <c>key_other</c>, then the key itself.
/// </summary>
public class PluralTests
{
    private static readonly Assembly Core = typeof(ZauberText).Assembly;
    private static readonly Assembly Components = typeof(TextProperty).Assembly;
    private static readonly Assembly Site = typeof(PluralTests).Assembly;
    private static readonly CldrPluralRules Rules = new();

    [Theory]
    // English: one is exactly 1 written without decimals ("1.0 items")
    [InlineData("en", "0", PluralCategory.Other)]
    [InlineData("en", "1", PluralCategory.One)]
    [InlineData("en", "2", PluralCategory.Other)]
    [InlineData("en", "21", PluralCategory.Other)]
    [InlineData("en", "1.0", PluralCategory.Other)]
    [InlineData("en-GB", "1", PluralCategory.One)]
    // French: 0 and 1 are one (and 1.5: "1,5 kilo"); a million is many ("un million de livres")
    [InlineData("fr", "0", PluralCategory.One)]
    [InlineData("fr", "1", PluralCategory.One)]
    [InlineData("fr", "1.5", PluralCategory.One)]
    [InlineData("fr", "2", PluralCategory.Other)]
    [InlineData("fr-CA", "0", PluralCategory.One)]
    [InlineData("fr", "1000000", PluralCategory.Many)]
    [InlineData("fr", "1000001", PluralCategory.Other)]
    // Polish: 1; 2–4 and 22–24 but not 12–14; the rest of the whole numbers; fractions are other
    [InlineData("pl", "1", PluralCategory.One)]
    [InlineData("pl", "2", PluralCategory.Few)]
    [InlineData("pl", "4", PluralCategory.Few)]
    [InlineData("pl", "5", PluralCategory.Many)]
    [InlineData("pl", "12", PluralCategory.Many)]
    [InlineData("pl", "21", PluralCategory.Many)]
    [InlineData("pl", "22", PluralCategory.Few)]
    [InlineData("pl", "0", PluralCategory.Many)]
    [InlineData("pl", "112", PluralCategory.Many)]
    [InlineData("pl", "1.5", PluralCategory.Other)]
    // Russian: 21 is one, 11 is many
    [InlineData("ru", "21", PluralCategory.One)]
    [InlineData("ru", "11", PluralCategory.Many)]
    [InlineData("ru", "3", PluralCategory.Few)]
    // Arabic: all six
    [InlineData("ar", "0", PluralCategory.Zero)]
    [InlineData("ar", "1", PluralCategory.One)]
    [InlineData("ar", "2", PluralCategory.Two)]
    [InlineData("ar", "3", PluralCategory.Few)]
    [InlineData("ar", "10", PluralCategory.Few)]
    [InlineData("ar", "103", PluralCategory.Few)]
    [InlineData("ar", "11", PluralCategory.Many)]
    [InlineData("ar", "99", PluralCategory.Many)]
    [InlineData("ar", "100", PluralCategory.Other)]
    [InlineData("ar-SA", "2", PluralCategory.Two)]
    // Welsh: all six, by exact numbers
    [InlineData("cy", "3", PluralCategory.Few)]
    [InlineData("cy", "6", PluralCategory.Many)]
    [InlineData("cy", "4", PluralCategory.Other)]
    // Latvian: zero is 0 and 10–20, 30, …
    [InlineData("lv", "11", PluralCategory.Zero)]
    [InlineData("lv", "21", PluralCategory.One)]
    // Portuguese: Brazil's rules are pt's (0 and 1 are one), Portugal's its own (only 1)
    [InlineData("pt-BR", "0", PluralCategory.One)]
    [InlineData("pt-PT", "0", PluralCategory.Other)]
    [InlineData("pt-PT", "1", PluralCategory.One)]
    // One form for every number; the parents' rules (zh-Hans-CN finds zh); no language at all
    [InlineData("ja", "1", PluralCategory.Other)]
    [InlineData("zh-Hans-CN", "1", PluralCategory.Other)]
    [InlineData("", "1", PluralCategory.Other)]
    public void D171_CLDR_s_rules_choose_the_category(string culture, string number, PluralCategory expected)
    {
        var value = decimal.Parse(number, CultureInfo.InvariantCulture);
        Assert.Equal(expected, Rules.GetCategory(CultureInfo.GetCultureInfo(culture), value));
        Assert.Equal(expected, Rules.GetCategory(CultureInfo.GetCultureInfo(culture), -value));
    }

    [Fact]
    public void D171_every_rule_of_CLDR_s_file_gives_its_own_samples()
    {
        // The file as Unicode published it, with the samples it lists for each category (TR35)
        using var stream = Core.GetManifestResourceStream(CldrPluralRules.ResourceName);
        Assert.NotNull(stream);
        var document = XDocument.Load(stream);
        var rules = CldrPluralRules.Parse(document);
        var checkedSamples = 0;
        var problems = new List<string>();
        foreach (var group in document.Descendants("pluralRules"))
        {
            var locales = ((string)group.Attribute("locales")!).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            foreach (var rule in group.Elements("pluralRule"))
            {
                var category = CldrPluralRules.ParseCategory((string)rule.Attribute("count")!);
                foreach (var sample in Samples(rule.Value))
                {
                    checkedSamples++;
                    var found = rules[locales[0]].Select(sample);
                    if (found != category)
                    {
                        problems.Add($"{locales[0]} {sample.ToString(CultureInfo.InvariantCulture)}: {found}, CLDR says {category}");
                    }
                }
            }

            Assert.All(locales, l => Assert.Same(rules[locales[0]], rules[l]));
        }

        Assert.True(checkedSamples > 2500, $"Only {checkedSamples} samples read: the sample reader is broken");
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
        Assert.Equal([PluralCategory.One, PluralCategory.Few, PluralCategory.Many, PluralCategory.Other],
            CldrPluralRules.Categories(CultureInfo.GetCultureInfo("pl")));
        Assert.Equal([PluralCategory.Other], CldrPluralRules.Categories(CultureInfo.GetCultureInfo("ja")));
    }

    // "@integer 0, 2~16, 100, … @decimal 0.0~1.5, 1c6": each number, ranges stepped by their last digit; the
    // compact numbers ("1c6", a million written 1 million) are left out, since a count is never one here
    private static IEnumerable<decimal> Samples(string rule)
    {
        var at = rule.IndexOf('@', StringComparison.Ordinal);
        if (at < 0)
        {
            yield break;
        }

        foreach (var part in rule[at..].Replace("@integer", ",", StringComparison.Ordinal)
                     .Replace("@decimal", ",", StringComparison.Ordinal).Split(','))
        {
            var sample = part.Trim();
            if (sample.Length == 0 || sample == "…" || sample.Contains('c', StringComparison.Ordinal) ||
                sample.Contains('e', StringComparison.Ordinal))
            {
                continue;
            }

            var range = sample.Split('~');
            var low = decimal.Parse(range[0], CultureInfo.InvariantCulture);
            var high = range.Length == 2 ? decimal.Parse(range[1], CultureInfo.InvariantCulture) : low;
            var step = 1m / (decimal)Math.Pow(10, low.Scale);
            for (var value = low; value <= high; value += step)
            {
                yield return value;
            }
        }
    }

    [Fact]
    public void D170_the_count_s_category_chooses_the_form_then_other_then_the_key_at_each_culture()
    {
        var zauber = new FakeLayer()
            .With("", "test_items_one", "One item").With("", "test_items_other", "{0} items")
            .With("", "test_named_other", "{1} has {0} items")
            .With("", "test_bare", "{0} bare");
        var french = new FakeLayer()
            .With("fr", "test_items_one", "{0} élément").With("fr", "test_items_other", "{0} éléments")
            .With("fr", "test_onlyOther_other", "{0} toujours")
            .With("fr", "test_old", "{0} ancienne traduction");
        var english = new FakeLayer().With("", "test_onlyOther_one", "One in English")
            .With("", "test_onlyOther_other", "{0} in English").With("", "test_old_other", "{0} in English")
            .With("", "test_english_one", "One in English").With("", "test_english_other", "{0} in English")
            .With("", "test_zero_zero", "Nothing").With("", "test_zero_other", "{0} things")
            .With("ar", "test_zero_zero", "لا شيء");
        var text = Localizer(french, zauber, english);

        using (Culture("en"))
        {
            Assert.Equal("One item", text.Plural("test_items", 1).Value);
            Assert.Equal("0 items", text.Plural("test_items", 0).Value);
            Assert.Equal("5 items", text.Plural("test_items", 5).Value);
            Assert.Equal("1.0 items", text.Plural("test_items", 1.0m).Value);
            // The count is {0}, the arguments after it {1}, {2}
            Assert.Equal("Ada has 3 items", text.Plural("test_named", 3, "Ada").Value);
            // No form at all: the key itself, formatted with the count
            Assert.Equal("4 bare", text.Plural("test_bare", 4).Value);
            // _zero is CLDR's zero category, which English does not have: 0 is other (ZA-320)
            Assert.Equal("0 things", text.Plural("test_zero", 0).Value);
            Assert.Equal("2 things", text.Plural("test_zero", 2).Value);
            Assert.Equal("test_items_one", text.Plural("test_items", 1).Name);
        }

        using (Culture("fr"))
        {
            // French: 0 is one
            Assert.Equal("0 élément", text.Plural("test_items", 0).Value);
            Assert.Equal("1 élément", text.Plural("test_items", 1).Value);
            Assert.Equal("2 éléments", text.Plural("test_items", 2).Value);
            // The French _other wins over the English _one: the culture is looked at first
            Assert.Equal("1 toujours", text.Plural("test_onlyOther", 1).Value);
            // A translation of the key itself (one written before its English had forms) still counts
            Assert.Equal("1 ancienne traduction", text.Plural("test_old", 1).Value);
            // No French: the English, by English's rule (0 is other in English, not one as in French)
            Assert.Equal("0 in English", text.Plural("test_english", 0).Value);
            Assert.Equal("One in English", text.Plural("test_english", 1).Value);
            Assert.Equal("0 things", text.Plural("test_zero", 0).Value);
        }

        using (Culture("ar"))
        {
            // Arabic's zero is 0; its two, not translated, falls back to the English, by English's rule
            Assert.Equal("لا شيء", text.Plural("test_zero", 0).Value);
            Assert.Equal("2 things", text.Plural("test_zero", 2).Value);
        }

        using (Culture("pl"))
        {
            // No Polish: English's rule at the English step (5 would be many in Polish)
            Assert.Equal("5 items", text.Plural("test_items", 5).Value);
            Assert.Equal("One item", text.Plural("test_items", 1).Value);
        }
    }

    [Fact]
    public void D170_a_missing_sentence_shows_its_key_and_a_form_that_does_not_format_shows_unformatted_each_logged_once()
    {
        var log = new RecordingLog();
        var text = new ZauberTextLocalizer(new ZauberTextCatalog([new FakeLayer().With("", "test_bad_other", "{2} items")]),
            Rules, log.CreateLogger<ZauberTextLocalizer>());

        using var _ = Culture("en");
        for (var i = 0; i < 3; i++)
        {
            var missing = text.Plural("test_missing", 2);
            Assert.True(missing.ResourceNotFound);
            Assert.Equal("test_missing", missing.Value);
            Assert.Equal("{2} items", text.Plural("test_bad", 2).Value);
        }

        Assert.Equal(2, log.Warnings.Count);
        Assert.Single(log.Warnings, w => w.Contains("test_missing", StringComparison.Ordinal));
        Assert.Single(log.Warnings, w => w.Contains("test_bad_other", StringComparison.Ordinal));
    }

    [Fact]
    public void D170_a_site_resource_replaces_one_form_and_a_translation_brings_its_language_s_forms()
    {
        // This test assembly is the site: ContextMenus.en.resx changes the English _one of ZauberCMS's
        // contextMenus_recycleBinItemsDeleted; ContextMenus.pl.resx has its Polish one, few and many
        var text = new ZauberTextLocalizer(
            ZauberTextCatalog.FromAssemblies([Core, Components, Site], [Core, Components], NullLoggerFactory.Instance),
            Rules, NullLogger<ZauberTextLocalizer>.Instance);

        using (Culture("en"))
        {
            Assert.Equal("The site's own sentence for one item", text.Plural("contextMenus_recycleBinItemsDeleted", 1).Value);
            // The other form stays ZauberCMS's
            Assert.Equal("Successfully deleted 3 items from the recycle bin.",
                text.Plural("contextMenus_recycleBinItemsDeleted", 3).Value);
        }

        using (Culture("de"))
        {
            // The site's file is English's: German gets ZauberCMS's English
            Assert.Equal("Successfully deleted one item from the recycle bin.",
                text.Plural("contextMenus_recycleBinItemsDeleted", 1).Value);
        }

        using (Culture("pl"))
        {
            Assert.Equal("Usunięto 1 element z kosza.", text.Plural("contextMenus_recycleBinItemsDeleted", 1).Value);
            Assert.Equal("Usunięto 3 elementy z kosza.", text.Plural("contextMenus_recycleBinItemsDeleted", 3).Value);
            Assert.Equal("Usunięto 22 elementy z kosza.", text.Plural("contextMenus_recycleBinItemsDeleted", 22).Value);
            Assert.Equal("Usunięto 5 elementów z kosza.", text.Plural("contextMenus_recycleBinItemsDeleted", 5).Value);
            Assert.Equal("Usunięto 12 elementów z kosza.", text.Plural("contextMenus_recycleBinItemsDeleted", 12).Value);
            // The translation has no _other (a fraction): ZauberCMS's English
            Assert.Equal("Successfully deleted 1.5 items from the recycle bin.",
                text.Plural("contextMenus_recycleBinItemsDeleted", 1.5m).Value);
        }
    }

    [Fact]
    public void D171_the_rules_are_replaceable_and_a_localiser_of_a_site_s_own_gets_the_forms_through_its_indexer()
    {
        // Registered after ZauberCMS's text, a site's rules replace CLDR's; before, they are kept
        var after = new ServiceCollection().AddLogging().AddZauberText([Core], [Core]);
        after.AddSingleton<IPluralRules, AlwaysFew>();
        using (var services = after.BuildServiceProvider())
        {
            Assert.IsType<AlwaysFew>(services.GetRequiredService<IPluralRules>());
        }

        var before = new ServiceCollection().AddLogging().AddSingleton<IPluralRules, AlwaysFew>();
        before.AddZauberText([Core], [Core]);
        using (var services = before.BuildServiceProvider())
        {
            Assert.IsType<AlwaysFew>(services.GetRequiredService<IPluralRules>());
        }

        var site = new ZauberTextLocalizer(new ZauberTextCatalog([
                new FakeLayer().With("", "test_items_few", "{0} (few)").With("", "test_items_other", "{0} (other)")
            ]),
            new AlwaysFew(), NullLogger<ZauberTextLocalizer>.Instance);
        using (Culture("en"))
        {
            Assert.Equal("1 (few)", site.Plural("test_items", 1).Value);
        }

        // A localiser of the site's own: the forms through its indexer, by CLDR's rules for the UI culture
        IStringLocalizer<ZauberText> own = new DictionaryLocalizer(new Dictionary<string, string>
        {
            ["test_items_one"] = "{0} thing", ["test_items_few"] = "{0} rzeczy", ["test_items_other"] = "{0} things",
            ["test_bare"] = "{0} bare"
        });
        using (Culture("pl"))
        {
            Assert.Equal("3 rzeczy", own.Plural("test_items", 3).Value);
            Assert.Equal("1 thing", own.Plural("test_items", 1).Value);
            Assert.Equal("5 things", own.Plural("test_items", 5).Value);
            Assert.Equal("7 bare", own.Plural("test_bare", 7).Value);
            Assert.True(own.Plural("test_missing", 7).ResourceNotFound);
        }

        // A localiser that implements IPluralStringLocalizer chooses the form itself (a site's own, or one that
        // wraps ZauberCMS's and passes the call on)
        IStringLocalizer<ZauberText> wrapping = new WrappingLocalizer(site);
        using (Culture("en"))
        {
            Assert.Equal("1 (few)", wrapping.Plural("test_items", 1).Value);
        }
    }

    [Fact]
    public void ZP032_a_form_its_language_does_not_have_is_logged_once_naming_the_file_the_key_and_the_culture()
    {
        // This test assembly is the site: ContextMenus.fr.resx has a _few (French has one, many and other) beside
        // French's three forms, and TestPlugin.resx, a file with no culture and so English, a _two beside _one, _other
        var log = new RecordingLog();
        var text = new ZauberTextLocalizer(
            ZauberTextCatalog.FromAssemblies([Core, Components, Site], [Core, Components], log),
            Rules, NullLogger<ZauberTextLocalizer>.Instance);

        for (var i = 0; i < 3; i++)
        {
            foreach (var culture in new[] { "fr", "fr-CA", "en", "de" })
            {
                using (Culture(culture))
                {
                    _ = text["general_save"].Value;
                    _ = text.Plural("contextMenus_recycleBinItemsDeleted", 3).Value;
                }
            }
        }

        // Once per form, when its file is read, not per lookup
        var neverShown = NeverShown(log);
        Assert.Equal(["contextMenus_recycleBinItemsDeleted_few", "testPlugin_filesImported_two"], neverShown.Keys);
        var site = Site.GetName().Name;
        Assert.Contains($".ZauberText.ContextMenus.fr.resources of {site} is never shown: fr has no _few form (its " +
                        "forms are _one, _many, _other)", neverShown["contextMenus_recycleBinItemsDeleted_few"],
            StringComparison.Ordinal);
        Assert.Contains($".ZauberText.TestPlugin.resources of {site} is never shown: English (the files with no " +
                        "culture) has no _two form (its forms are _one, _other)",
            neverShown["testPlugin_filesImported_two"], StringComparison.Ordinal);

        // The file is read as before: French's own forms are chosen
        using (Culture("fr"))
        {
            Assert.Equal("1 élément supprimé de la corbeille.", text.Plural("contextMenus_recycleBinItemsDeleted", 1).Value);
            Assert.Equal("3 éléments supprimés de la corbeille.", text.Plural("contextMenus_recycleBinItemsDeleted", 3).Value);
        }
    }

    [Fact]
    public void ZP032_ZauberCMS_s_own_files_have_no_form_their_language_lacks_in_any_language()
    {
        // The files with no culture are English, so their _one is a form even where the asked language has none
        // (Japanese has only other)
        var log = new RecordingLog();
        var catalog = ZauberTextCatalog.FromAssemblies([Core, Components], [Core, Components], log);
        foreach (var name in new[] { "en", "en-GB", "fr", "pl", "ru", "ar", "cy", "lv", "ja" })
        {
            Assert.NotEmpty(catalog.All(CultureInfo.GetCultureInfo(name), includeParentCultures: true));
        }

        Assert.Empty(log.Warnings);
    }

    [Fact]
    public void ZP032_the_forms_are_checked_against_the_site_s_rules()
    {
        // A site's rules registered after ZauberCMS's text: French has few and other there, so its one and many are
        // the forms never shown, and its few is not
        var log = new RecordingLog();
        var services = new ServiceCollection().AddLogging();
        services.AddSingleton<ILoggerFactory>(log);
        services.AddZauberText([Core, Components, Site], [Core, Components]);
        services.AddSingleton<IPluralRules, FrenchFewAndOther>();
        using (var provider = services.BuildServiceProvider())
        {
            _ = provider.GetRequiredService<ZauberTextCatalog>().All(CultureInfo.GetCultureInfo("fr"), includeParentCultures: true);
        }

        Assert.Equal(["contextMenus_recycleBinItemsDeleted_many", "contextMenus_recycleBinItemsDeleted_one",
            "testPlugin_filesImported_two"], NeverShown(log).Keys);

        // Rules that do not say which categories a language has warn about nothing
        var quiet = new RecordingLog();
        _ = ZauberTextCatalog.FromAssemblies([Core, Components, Site], [Core, Components], quiet, new AlwaysFew())
            .All(CultureInfo.GetCultureInfo("fr"), includeParentCultures: true);
        Assert.Empty(NeverShown(quiet));

        // Rules that fail to say: the text is still read, and the check says why it was not made
        var failing = new RecordingLog();
        var catalog = ZauberTextCatalog.FromAssemblies([Core, Components, Site], [Core, Components], failing,
            new FailingCategories());
        Assert.Equal("Enregistrer", catalog.Find("general_save", CultureInfo.GetCultureInfo("fr")));
        Assert.Empty(NeverShown(failing));
        Assert.Contains(failing.Warnings, w => w.StartsWith("FailingCategories.GetCategories failed for fr", StringComparison.Ordinal));
    }

    // The "never shown" warnings by the form's key ("The plural form {key} in …")
    private static SortedDictionary<string, string> NeverShown(RecordingLog log) =>
        new(log.Warnings.Where(w => w.Contains(" is never shown: ", StringComparison.Ordinal))
            .ToDictionary(w => w.Split(' ')[3], w => w, StringComparer.Ordinal), StringComparer.Ordinal);

    [Fact]
    public void D170_ZauberCMS_s_own_count_sentences_read_right_in_English_through_the_bootstrap()
    {
        using var services = new ServiceCollection().AddLogging()
            .AddZauberText([Core, Components], [Core, Components]).BuildServiceProvider();
        var text = services.GetRequiredService<IStringLocalizer<ZauberText>>();
        using var _ = Culture("en");

        // D160's two keys are the forms now
        Assert.Equal("Successfully deleted one item from the recycle bin.", text.Plural("contextMenus_recycleBinItemsDeleted", 1).Value);
        Assert.Equal("Successfully deleted 2 items from the recycle bin.", text.Plural("contextMenus_recycleBinItemsDeleted", 2).Value);
        // A sentence with its count not first: {0} is the count
        Assert.Equal("Usage Permanently delete all 4 items in the media recycle bin and their files? This can't be undone.",
            text.Plural("contextMenus_emptyMediaRecycleBinConfirm", 4, "Usage").Value);
        Assert.Equal("Ada, Bob and 3 more", text.Plural("contextMenus_mediaUsageNamesAndMore", 3, "Ada, Bob").Value);
        // "item(s)" is gone: each count reads right
        Assert.Equal("1 folder in the recycle bin still has live media in it and was kept", text.Plural("media_foldersKept", 1).Value);
        Assert.Equal("2 folders in the recycle bin still have live media in them and were kept", text.Plural("media_foldersKept", 2).Value);
        // Two counts: the second is a phrase of its own with its own form
        Assert.Equal("Successfully deleted 1 audit record older than 1 day",
            text.Plural("audit_oldRecordsDeleted", 1, text.Plural("audit_daysKept", 1).Value).Value);
        Assert.Equal("Successfully deleted 40 audit records older than 30 days",
            text.Plural("audit_oldRecordsDeleted", 40, text.Plural("audit_daysKept", 30).Value).Value);
        // The role-delete refusal names what the role restricts, never a count of 0 (ZP-033): pages, media or both
        Assert.Equal("Editors restricts one page to its members; deleting it would open that page to everyone. Take the role off its access first",
            text.Plural("membership_roleRestrictsPages", 1, "Editors").Value);
        Assert.Equal("Editors restricts 3 pages to its members; deleting it would open them to everyone. Take the role off their access first",
            text.Plural("membership_roleRestrictsPages", 3, "Editors").Value);
        Assert.Equal("Editors restricts one media item to its members; deleting it would open that item to everyone. Take the role off its access first",
            text.Plural("membership_roleRestrictsMedia", 1, "Editors").Value);
        Assert.Equal("Editors restricts 2 media items to its members; deleting it would open them to everyone. Take the role off their access first",
            text.Plural("membership_roleRestrictsMedia", 2, "Editors").Value);
        Assert.Equal("Editors restricts 1 page and 1 media item to its members; deleting it would open them to everyone. Take the role off their access first",
            text.Plural("membership_roleRestrictsContent", 2, "Editors", text.Plural("membership_restrictedPages", 1).Value,
                text.Plural("membership_restrictedMedia", 1).Value).Value);
        Assert.Equal("Editors restricts 2 pages and 3 media items to its members; deleting it would open them to everyone. Take the role off their access first",
            text.Plural("membership_roleRestrictsContent", 5, "Editors", text.Plural("membership_restrictedPages", 2).Value,
                text.Plural("membership_restrictedMedia", 3).Value).Value);
        // A phrase without the number: "to a tab" or "to tabs" by the tabs' count (ZA-322)
        Assert.Equal("3 orphaned properties were reassigned to a tab",
            text.Plural("structure_orphanedPropertiesReassigned", 3, text.Plural("structure_reassignedTabs", 1).Value).Value);
        Assert.Equal("1 orphaned property was reassigned to a tab",
            text.Plural("structure_orphanedPropertiesReassigned", 1, text.Plural("structure_reassignedTabs", 1).Value).Value);
        Assert.Equal("Deleted 1 item, 2 failed.",
            text.Plural("contextMenus_recycleBinItemsPartlyDeleted", 1, text.Plural("contextMenus_recycleBinItemsFailed", 2).Value).Value);
        // ASP.NET Identity's English for any other count (D131), and English for one
        Assert.Equal("Passwords must be at least 8 characters.", text.Plural("membership_identityPasswordTooShort", 8).Value);
        Assert.Equal("Passwords must be at least 1 character.", text.Plural("membership_identityPasswordTooShort", 1).Value);
    }

    private static ZauberTextLocalizer Localizer(params IZauberTextLayer[] layers) =>
        new(new ZauberTextCatalog(layers), Rules, NullLogger<ZauberTextLocalizer>.Instance);

    private static CultureScope Culture(string name) => new(CultureInfo.GetCultureInfo(name));

    private sealed class CultureScope : IDisposable
    {
        private readonly (CultureInfo, CultureInfo) _previous = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);

        public CultureScope(CultureInfo culture)
        {
            // Formatting in the invariant culture keeps "1.5" a point in every language
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentUICulture = culture;
        }

        public void Dispose() => (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = _previous;
    }

    private sealed class AlwaysFew : IPluralRules
    {
        public PluralCategory GetCategory(CultureInfo culture, decimal number) => PluralCategory.Few;
    }

    // A site's rules that change one language and ask CLDR's for the rest (Docs/AdminUI.md, "The rules")
    private sealed class FrenchFewAndOther : IPluralRules
    {
        public PluralCategory GetCategory(CultureInfo culture, decimal number) =>
            culture.TwoLetterISOLanguageName == "fr" ? PluralCategory.Few : Rules.GetCategory(culture, number);

        public IReadOnlyCollection<PluralCategory> GetCategories(CultureInfo culture) =>
            culture.TwoLetterISOLanguageName == "fr" ? [PluralCategory.Few, PluralCategory.Other] : Rules.GetCategories(culture);
    }

    private sealed class FailingCategories : IPluralRules
    {
        public PluralCategory GetCategory(CultureInfo culture, decimal number) => PluralCategory.Other;

        public IReadOnlyCollection<PluralCategory> GetCategories(CultureInfo culture) =>
            throw new InvalidOperationException("The site's rules failed");
    }

    private sealed class WrappingLocalizer(ZauberTextLocalizer inner) : IStringLocalizer<ZauberText>, IPluralStringLocalizer
    {
        public LocalizedString this[string name] => inner[name];
        public LocalizedString this[string name, params object[] arguments] => inner[name, arguments];
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => inner.GetAllStrings(includeParentCultures);
        public LocalizedString Plural(string name, decimal count, object[] arguments) => inner.Plural(name, count, arguments);
    }

    private sealed class DictionaryLocalizer(Dictionary<string, string> texts) : IStringLocalizer<ZauberText>
    {
        public LocalizedString this[string name] => texts.TryGetValue(name, out var value)
            ? new LocalizedString(name, value)
            : new LocalizedString(name, name, resourceNotFound: true);

        public LocalizedString this[string name, params object[] arguments] => this[name] is { ResourceNotFound: false } found
            ? new LocalizedString(name, string.Format(CultureInfo.InvariantCulture, found.Value, arguments))
            : this[name];

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) =>
            texts.Select(t => new LocalizedString(t.Key, t.Value));
    }

    /// <summary>The warnings logged through it, as text.</summary>
    private sealed class RecordingLog : ILoggerFactory, ILogger
    {
        public List<string> Warnings { get; } = [];

        public ILogger CreateLogger(string categoryName) => this;
        public void AddProvider(ILoggerProvider provider) { }
        public void Dispose() { }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Warning)
            {
                Warnings.Add(formatter(state, exception));
            }
        }
    }

    private sealed class FakeLayer : IZauberTextLayer
    {
        private readonly Dictionary<string, Dictionary<string, string>> _cultures = new(StringComparer.Ordinal);

        public FakeLayer With(string culture, string key, string value)
        {
            if (!_cultures.TryGetValue(culture, out var table))
            {
                _cultures[culture] = table = new Dictionary<string, string>(StringComparer.Ordinal);
            }

            table[key] = value;
            return this;
        }

        public IReadOnlyDictionary<string, string> Load(CultureInfo culture) =>
            _cultures.TryGetValue(culture.Name, out var table) ? table : new Dictionary<string, string>();
    }
}
