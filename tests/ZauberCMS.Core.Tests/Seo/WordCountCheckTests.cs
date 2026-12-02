using HtmlAgilityPack;
using ZauberCMS.Core.Seo.Checks;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;
using ContentItemModel = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Core.Tests.Seo;

/// <summary>
/// UI redesign R7.5 (ZA-1182): the word count check said nothing for a page of 500 words or more, so it vanished from
/// the SEO checker's results while every other check says it passed; it now says the count as a passed check
/// (<c>seo_wordCountGood</c>). Under 250 words it is an error, under 500 a warning, as before.
/// </summary>
public class WordCountCheckTests
{
    private static HtmlDocument PageOf(int words)
    {
        var document = new HtmlDocument();
        document.LoadHtml($"<html><body><p>{string.Join(' ', Enumerable.Repeat("terrace", words))}</p></body></html>");
        return document;
    }

    [Fact]
    public async Task Long_page_reports_success()
    {
        var check = new WordCountCheck(TestText.Localizer);

        var result = await check.Check("https://example.com/", PageOf(612), new ContentItemModel());

        Assert.Equal("Word count check", result.Name);
        var item = Assert.Single(result.Items);
        Assert.Equal(AlertType.Success, item.Status);
        Assert.Equal("Page contains 612 words.", item.DefaultMessage);
    }

    [Theory]
    [InlineData(120, AlertType.Error, "Page contains only 120 words. Consider adding more content for better SEO.")]
    [InlineData(412, AlertType.Warning, "Page contains 412 words. While acceptable, more content may improve SEO.")]
    [InlineData(500, AlertType.Success, "Page contains 500 words.")]
    public async Task Each_count_is_one_result(int words, AlertType status, string message)
    {
        var check = new WordCountCheck(TestText.Localizer);

        // The page checker gives no page (ISeoCheck's content is null there): the check reads only the HTML
        var result = await check.Check("https://example.com/", PageOf(words), null!);

        var item = Assert.Single(result.Items);
        Assert.Equal(status, item.Status);
        Assert.Equal(message, item.DefaultMessage);
    }
}
