using System.Globalization;
using System.Linq.Dynamic.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using ZauberCMS.Components.Admin.SettingsSection;
using ZauberCMS.Components.Shared;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Languages.Models;
using ZauberCMS.Core.Localization;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// Roadmap R7.3 and R7.4 (mock-ups <c>admin/p03-d</c>, <c>p03-f</c>, <c>p07-a</c>, <c>p21-a</c>, <c>p21-b</c>): what the
/// dictionary and the audit log work out for their rows. The toolbar filter is a grid filter string with what was typed
/// as a literal in it, any case; the dictionary's stacked line names the languages an item has no text in; the audit
/// log's dates are "Today, 09:12", "Yesterday, 17:05", else the date and time; its page is 25 entries, newest first.
/// </summary>
public class SettingsListsTests
{
    private static readonly ServiceProvider TextServices = AdminRenderer.CreateServices(_ => { });
    private static IStringLocalizer<ZauberText> Text => TextServices.GetRequiredService<IStringLocalizer<ZauberText>>();

    private sealed record Row(string? Key);

    private static readonly Row[] Rows =
    [
        new("Footer.Copyright"), new("footer.newsletter"), new(null), new("He said \"hi\""), new(@"C:\path\file"),
        new("Contact.Sent")
    ];

    private static string[] Matching(string typed)
    {
        var filter = SettingsFilters.Contains(nameof(Row.Key), typed);
        Assert.NotNull(filter);
        return Rows.AsQueryable().Where(filter).Select(r => r.Key!).ToArray();
    }

    [Fact]
    public void The_filter_finds_the_text_in_any_case_and_takes_what_was_typed_as_text()
    {
        Assert.Equal(["Footer.Copyright", "footer.newsletter"], Matching("FOOTER"));
        Assert.Equal(["Footer.Copyright", "footer.newsletter"], Matching("  footer "));
        Assert.Equal(["He said \"hi\""], Matching("\"hi\""));
        Assert.Equal([@"C:\path\file"], Matching(@"\path\"));
        // An attempt to end the literal and add a condition is only text to look for
        Assert.Empty(Matching("\") || true || (\""));
        Assert.Empty(Matching("x\\\") || true || (\"x"));
        // Nothing typed: no filter
        Assert.Null(SettingsFilters.Contains(nameof(Row.Key), "  "));
        Assert.Null(SettingsFilters.Contains(nameof(Row.Key), null));
    }

    [Fact]
    public void A_dictionary_item_s_stacked_line_names_the_languages_it_has_no_text_in()
    {
        var english = new Language { Id = Guid.NewGuid(), LanguageCultureName = "English (United Kingdom)" };
        var french = new Language { Id = Guid.NewGuid(), LanguageCultureName = "French (France)" };
        var welsh = new Language { Id = Guid.NewGuid(), LanguageCultureName = "Welsh (United Kingdom)" };
        var item = new LanguageDictionary { Key = "Journal.MinutesRead" };
        item.Texts.Add(new LanguageText { LanguageId = english.Id, Value = "{0} min read" });
        item.Texts.Add(new LanguageText { LanguageId = welsh.Id, Value = "  " });

        Assert.True(LanguageDictionaries.HasText(item, english));
        // A text that is only spaces renders as nothing: it is no text
        Assert.False(LanguageDictionaries.HasText(item, welsh));
        Assert.False(LanguageDictionaries.HasText(item, french));
        Assert.Equal("No text in French (France), Welsh (United Kingdom)",
            LanguageDictionaries.TextsLine(Text, item, [english, french, welsh]));
        Assert.Equal("Text in every language", LanguageDictionaries.TextsLine(Text, item, [english]));
    }

    [Fact]
    public void An_audit_date_is_today_yesterday_or_the_date_with_its_time()
    {
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("en-GB");
        try
        {
            var now = new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Local);
            DateTime Stored(DateTime local) => local.ToUniversalTime();

            Assert.Equal("Today, 09:12", AdminDateText.DateAndTime(Text, Stored(new DateTime(2026, 12, 2, 9, 12, 0, DateTimeKind.Local)), now));
            Assert.Equal("Yesterday, 17:05", AdminDateText.DateAndTime(Text, Stored(new DateTime(2026, 12, 1, 17, 5, 0, DateTimeKind.Local)), now));
            Assert.Equal("29 Nov 2026, 15:12", AdminDateText.DateAndTime(Text, Stored(new DateTime(2026, 11, 29, 15, 12, 0, DateTimeKind.Local)), now));
            // Stored as UTC with no kind, as the database gives it back
            var unspecified = DateTime.SpecifyKind(Stored(new DateTime(2026, 12, 2, 8, 40, 0, DateTimeKind.Local)), DateTimeKind.Unspecified);
            Assert.Equal("Today, 08:40", AdminDateText.DateAndTime(Text, unspecified, now));
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Fact]
    public void The_audit_log_asks_for_25_newest_first_filtered_by_description()
    {
        var query = AuditLog.Query(50, "Islington rooftop", ascending: false);
        Assert.Equal((50, 25, "DateCreated desc"), (query.Skip, query.Take, query.OrderBy));
        Assert.Equal("x => (x.Description ?? \"\").ToLower().Contains(\"Islington rooftop\".ToLower())", query.Filter);
        Assert.Equal("DateCreated asc", AuditLog.Query(0, null, ascending: true).OrderBy);
        Assert.Null(AuditLog.Query(0, null, ascending: false).Filter);
    }
}
