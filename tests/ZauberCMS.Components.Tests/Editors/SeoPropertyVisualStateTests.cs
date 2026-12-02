using System.Text.Json;
using Blazored.Modal.Services;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Services;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Seo.Models;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The SEO property (E13, UI redesign R3.17; mock-up <c>editors/e13-a</c>; RV-34): a full-width row by default, its
/// own tabs on top, its fields as property rows; a long title or description is the warning alert tied to its box;
/// read-only every field is text.
/// </summary>
public class SeoPropertyVisualStateTests
{
    [Fact]
    public void Default_full_width_tabs_on_top_and_the_fields_as_rows()
    {
        Assert.True(new SeoProperty().FullWidth);
        using var context = NewContext();
        var host = EditorHost.Render<SeoProperty>(context, "SEO", Seo("Navarino Road retrofit | Fenwick Hale", "A short description."));

        // Tabs on top (they were on the left), as the workspace's
        var tabs = host.Rendered.Find(".rz-tabview");
        Assert.Contains("rz-tabview-top", tabs.ClassList);
        Assert.Equal(["Fields", "Sitemap", "SEO checker"],
            host.Rendered.FindAll(".rz-tabview-nav [role=tab]").Select(t => t.TextContent.Trim()));

        var title = host.Rendered.Find("input[name$=PageTitle]");
        Assert.Contains("rz-textbox", title.ClassList);
        Assert.Equal("80", title.GetAttribute("maxlength"));
        Assert.Equal($"{title.GetAttribute("id")}Description", title.GetAttribute("aria-describedby"));
        Assert.Empty(host.Rendered.FindAll(".zauber-alert"));
        Assert.Empty(host.Rendered.FindAll(".zauber-ro"));
    }

    [Fact]
    public void A_title_over_60_characters_is_the_warning_alert_tied_to_its_box()
    {
        using var context = NewContext();
        const string long61 = "Retrofit first: a Victorian terrace in Hackney | Fenwick Hale";
        var host = EditorHost.Render<SeoProperty>(context, "SEO", Seo(long61, null));

        var alert = host.Rendered.Find("[role=status] .zauber-alert.zauber-alert-warning.zauber-alert-compact");
        Assert.Contains("Page title is 61 characters", alert.TextContent);
        var title = host.Rendered.Find("input[name$=PageTitle]");
        Assert.EndsWith(" " + alert.GetAttribute("id"), title.GetAttribute("aria-describedby"));
    }

    // Bug (R3.17, for Lee's M3 review): the meta description's box stopped at 160 (MaxLength="160", SeoProperty.razor:45),
    // so its warning over 160 (:46-51) could never show. Search engines cut a long one, they do not refuse it: the box
    // takes it and the warning says so
    [Fact]
    public void A_meta_description_over_160_characters_is_taken_and_warned_about()
    {
        using var context = NewContext();
        var description = new string('a', 170);
        var host = EditorHost.Render<SeoProperty>(context, "SEO", Seo(null, description));

        var box = host.Rendered.Find("textarea[name$=MetaDescription]");
        Assert.Null(box.GetAttribute("maxlength"));
        var alert = host.Rendered.Find("[role=status] .zauber-alert-warning.zauber-alert-compact");
        Assert.Contains("Meta description is 170 characters", alert.TextContent);
        Assert.EndsWith(" " + alert.GetAttribute("id"), box.GetAttribute("aria-describedby"));
    }

    [Fact]
    public void Read_only_every_field_as_text()
    {
        using var context = NewContext();
        var host = EditorHost.Render<SeoProperty>(context, "SEO",
            Seo("Navarino Road retrofit | Fenwick Hale", "We rebuilt a damp 1880s terrace."), readOnly: true);

        var texts = host.Rendered.FindAll(".zauber-ro");
        Assert.Equal("Navarino Road retrofit | Fenwick Hale", texts[0].TextContent);
        // A read-only text box, so its label names it (aria-labelledby needs a role)
        Assert.All(texts, t => Assert.Equal("textbox", t.GetAttribute("role")));
        Assert.All(texts, t => Assert.Equal("true", t.GetAttribute("aria-readonly")));
        Assert.Contains("multi", texts[1].ClassList);
        Assert.Equal("We rebuilt a damp 1880s terrace.", texts[1].TextContent);
        Assert.Equal("No", texts[2].TextContent);
        // Each named by its label, which names no box now
        var label = host.Rendered.Find($"#{texts[0].GetAttribute("aria-labelledby")}");
        Assert.Equal("Page title", label.TextContent.Trim());
        Assert.Null(label.GetAttribute("for"));
        Assert.Empty(host.Rendered.FindAll("input[name$=PageTitle], textarea, .rz-switch"));
        // The tabs stay: the checker still reads the page
        Assert.Equal(3, host.Rendered.FindAll(".rz-tabview-nav [role=tab]").Count);
    }

    private static string Seo(string? title, string? description) =>
        JsonSerializer.Serialize(new Meta { PageTitle = title, MetaDescription = description });

    private static AdminTestContext NewContext()
    {
        var context = new AdminTestContext();
        context.Services.AddSingleton<ExtensionManager>();
        // The media picker in the SEO editor writes its thumbnails through the site's writer of image addresses
        context.Services.AddSingleton<IImageUrlGenerator, ImageResizeUrlGenerator>();
        context.Services.AddSingleton(Fake<IModalService>.Create((method, _) =>
            throw new InvalidOperationException($"{method.Name} was not expected")));
        context.Services.AddSingleton(Fake<IHttpClientFactory>.Create((method, _) =>
            throw new InvalidOperationException($"{method.Name} was not expected")));
        return context;
    }
}
