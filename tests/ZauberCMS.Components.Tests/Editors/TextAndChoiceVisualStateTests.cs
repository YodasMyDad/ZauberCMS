using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Content.Validation;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Validation;

namespace ZauberCMS.Components.Tests.Editors;

// R3.17, E01 (mock-up editors/e01-a): each editor's default, error and read-only states as the content page hosts them.
// Focus is drawn by the stylesheet (:focus-visible), so it is checked in the browser (E2E), not here.

/// <summary>The text box: the counter "46 / 70" as its description, its error edge, read-only as text.</summary>
public class TextPropertyVisualStateTests
{
    private const string Title = "Retrofit first: a Victorian terrace in Hackney";

    [Fact]
    public void Default_shows_the_counter_always_as_the_box_s_description()
    {
        using var context = new AdminTestContext();
        var host = new EditorHost();
        var cut = host.Render<TextProperty>(context, Title, "{\"MaxLength\":70}");

        var meta = cut.Find(".zauber-field-meta");
        Assert.Equal("46 / 70", meta.QuerySelector("[aria-hidden=true]")!.TextContent);
        Assert.Equal("46 of 70 characters", meta.QuerySelector(".zauber-visually-hidden")!.TextContent);
        var counterId = meta.QuerySelector("span[id]")!.Id!;
        Assert.Contains(counterId, cut.Find("input").GetAttribute("aria-describedby")!.Split(' '));
        Assert.Equal("Title", cut.Find("input").GetAttribute("aria-label"));
        Assert.DoesNotContain("Max length", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void The_counter_follows_the_typing_before_the_value_is_committed()
    {
        using var context = new AdminTestContext();
        var host = new EditorHost();
        var cut = host.Render<TextProperty>(context, string.Empty, "{\"MaxLength\":70}");
        Assert.Equal("0 / 70", cut.Find(".zauber-field-meta [aria-hidden=true]").TextContent);

        cut.Find("input").Input("Retrofit");
        Assert.Equal("8 / 70", cut.Find(".zauber-field-meta [aria-hidden=true]").TextContent);
        Assert.Empty(host.Values);
    }

    [Fact]
    public void Without_a_limit_there_is_no_counter()
    {
        using var context = new AdminTestContext();
        var cut = new EditorHost().Render<TextProperty>(context, Title);
        Assert.Empty(cut.FindAll(".zauber-field-meta"));
    }

    [Fact]
    public void Error_marks_the_box_and_draws_no_line_beside_the_editor()
    {
        using var context = new AdminTestContext();
        var host = new EditorHost();
        host.Refuse("Title is required");
        var cut = host.Render<TextProperty>(context, string.Empty, "{\"MaxLength\":70}");

        var input = cut.Find("input");
        Assert.Equal("true", input.GetAttribute("aria-invalid"));
        var describedBy = input.GetAttribute("aria-describedby")!.Split(' ');
        var message = cut.Find(".zauber-field-message");
        Assert.Contains(message.Id!, describedBy);
        Assert.Contains("Title is required", message.TextContent, StringComparison.Ordinal);
        // The control draws the error itself: its group keeps the mark but holds the editor's own states
        var group = cut.Find("[data-zauber-invalid=true]");
        Assert.NotNull(group.QuerySelector(":scope > .zauber-editor-states"));
    }

    [Fact]
    public void Read_only_is_the_value_as_text_in_a_read_only_box_with_no_counter()
    {
        using var context = new AdminTestContext();
        var cut = new EditorHost().Render<TextProperty>(context, Title, "{\"MaxLength\":70}", readOnly: true);

        var input = cut.Find("input");
        Assert.True(input.HasAttribute("readonly"));
        Assert.False(input.HasAttribute("disabled"));
        Assert.Contains("zauber-ro", input.ClassList);
        Assert.Equal(Title, input.GetAttribute("value"));
        Assert.Empty(cut.FindAll(".zauber-field-meta"));
    }
}

/// <summary>The text area: the counter, its error edge, read-only as text.</summary>
public class TextAreaPropertyVisualStateTests
{
    private static readonly string Summary = new('a', 136);

    [Fact]
    public void Default_shows_the_counter_always()
    {
        using var context = new AdminTestContext();
        var cut = new EditorHost("Summary").Render<TextAreaProperty>(context, Summary, "{\"MaxLength\":160}");
        Assert.Equal("136 / 160", cut.Find(".zauber-field-meta [aria-hidden=true]").TextContent);
        Assert.Equal("136 of 160 characters", cut.Find(".zauber-field-meta .zauber-visually-hidden").TextContent);
        cut.Find("textarea").Input("Retrofit");
        Assert.Equal("8 / 160", cut.Find(".zauber-field-meta [aria-hidden=true]").TextContent);
    }

    [Fact]
    public void Error_marks_the_text_area()
    {
        using var context = new AdminTestContext();
        var host = new EditorHost("Summary");
        host.Refuse("Add a summary. It appears on cards and in search results.");
        var cut = host.Render<TextAreaProperty>(context, string.Empty, "{\"MaxLength\":160}");
        Assert.Equal("true", cut.Find("textarea").GetAttribute("aria-invalid"));
    }

    [Fact]
    public void Read_only_is_the_value_as_text_with_no_counter()
    {
        using var context = new AdminTestContext();
        var cut = new EditorHost("Summary").Render<TextAreaProperty>(context, Summary, "{\"MaxLength\":160}", readOnly: true);
        var area = cut.Find("textarea");
        Assert.True(area.HasAttribute("readonly"));
        Assert.Contains("zauber-ro", area.ClassList);
        Assert.Empty(cut.FindAll(".zauber-field-meta"));
    }
}

/// <summary>The numeric stepper: empty stays empty (ZA-850), read-only as text with no arrows.</summary>
public class NumericPropertyVisualStateTests
{
    [Fact]
    public void Default_is_the_stepper()
    {
        using var context = new AdminTestContext();
        var cut = new EditorHost("Floor area").Render<NumericProperty>(context, "142");
        var numeric = cut.Find(".rz-numeric");
        Assert.Contains("zauber-num", numeric.ClassList);
        Assert.Equal("142", cut.Find("input").GetAttribute("value"));
        Assert.Equal(2, cut.FindAll(".rz-numeric-button").Count);
    }

    [Fact]
    public void Error_marks_the_input()
    {
        using var context = new AdminTestContext();
        var host = new EditorHost("Floor area");
        host.Refuse("Floor area is required");
        var cut = host.Render<NumericProperty>(context, string.Empty);
        Assert.Equal("true", cut.Find("input").GetAttribute("aria-invalid"));
    }

    [Fact]
    public void Read_only_is_the_value_as_text_with_no_arrows()
    {
        using var context = new AdminTestContext();
        var cut = new EditorHost("Floor area").Render<NumericProperty>(context, "142", readOnly: true);
        var input = cut.Find("input");
        Assert.True(input.HasAttribute("readonly"));
        Assert.Contains("zauber-ro", input.ClassList);
        Assert.Equal("142", input.GetAttribute("value"));
        Assert.Empty(cut.FindAll(".rz-numeric-button"));
    }
}

/// <summary>ZA-850: an empty numeric value showed 0 while the save found it empty.</summary>
public class NumericPropertyTests
{
    [Fact]
    public void Empty_value_stays_empty()
    {
        using var context = new AdminTestContext();
        var host = new EditorHost("Floor area");
        var cut = host.Render<NumericProperty>(context, string.Empty);
        Assert.True(string.IsNullOrEmpty(cut.Find("input").GetAttribute("value")));

        // A value typed and cleared again is empty, not 0
        cut.Find("input").Change("12");
        cut.Find("input").Change(string.Empty);
        Assert.Equal(["12", string.Empty], host.Values);
    }
}

/// <summary>The switch: no edge in error, read-only as "On" or "Off".</summary>
public class SwitchPropertyVisualStateTests
{
    [Fact]
    public void Default_is_a_switch_named_by_the_property()
    {
        using var context = new AdminTestContext();
        var cut = new EditorHost("Featured").Render<SwitchProperty>(context, "True");
        var input = cut.Find("input[role=switch], input[type=checkbox]");
        Assert.Equal("Featured", input.GetAttribute("aria-label"));
        Assert.Contains("rz-switch-checked", cut.Find(".rz-switch").ClassList);
    }

    [Fact]
    public void Error_marks_the_input_and_the_message_carries_it()
    {
        using var context = new AdminTestContext();
        var host = new EditorHost("Featured");
        host.Refuse("Featured is required");
        var cut = host.Render<SwitchProperty>(context, string.Empty);
        Assert.Equal("true", cut.Find("input[role=switch], input[type=checkbox]").GetAttribute("aria-invalid"));
        Assert.NotNull(cut.Find("[data-zauber-invalid=true]").QuerySelector(":scope > .zauber-editor-states"));
    }

    [Theory]
    [InlineData("True", "On")]
    [InlineData("False", "Off")]
    [InlineData("", "Off")]
    public void Read_only_is_on_or_off_as_text(string value, string text)
    {
        using var context = new AdminTestContext();
        var cut = new EditorHost("Featured").Render<SwitchProperty>(context, value, readOnly: true);
        var shown = cut.Find(".zauber-ro");
        Assert.Equal(text, shown.TextContent.Trim());
        Assert.Equal("true", shown.GetAttribute("aria-readonly"));
        Assert.Equal("Featured", shown.GetAttribute("aria-label"));
        Assert.Empty(cut.FindAll(".rz-switch"));
    }
}

/// <summary>ZA-851: a required switch passed once it had been turned off; it must be on, as Umbraco's mandatory toggle.</summary>
public class SwitchPropertyTests
{
    [Fact]
    public async Task Required_switch_must_be_on()
    {
        using var context = new AdminTestContext();
        var text = context.Services.GetRequiredService<IStringLocalizer<ZauberText>>();
        var featured = new PropertyType
        {
            Name = "Featured", Alias = "featured", IsRequired = true, ComponentAlias = "ZauberCMS.TrueFalse",
            Component = typeof(SwitchProperty).FullName
        };
        var type = new ContentType { Name = "Article", Alias = "article", ContentProperties = [featured] };
        var service = Fake<IContentService>.Create((method, _) => method.Name switch
        {
            nameof(IContentService.GetContentTypeAsync) => Task.FromResult<ContentType?>(type),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        });
        var validator = new ValidateContent(service, text);

        async Task<List<string>> MessagesFor(string? value)
        {
            var page = new Content { Name = "Retrofit first", ContentTypeId = type.Id };
            if (value != null)
            {
                page.PropertyData.Add(new ContentPropertyValue { ContentTypePropertyId = featured.Id, Alias = "featured", Value = value });
            }

            var result = await validator.Validate(page);
            var field = ValidationFields.PropertyValue(featured.Id);
            return result.FieldErrors.Where(e => e.Field == field).Select(e => e.Message).ToList();
        }

        Assert.Equal(["Featured is required"], await MessagesFor("False"));
        Assert.Equal(["Featured is required"], await MessagesFor("false"));
        Assert.Equal(["Featured is required"], await MessagesFor(""));
        Assert.Equal(["Featured is required"], await MessagesFor(null));
        Assert.Empty(await MessagesFor("True"));

        // Only the switch: another editor's "False" is a value
        Assert.True(PropertyPatterns.IsMissing(featured, "False"));
        Assert.False(PropertyPatterns.IsMissing(new PropertyType { ComponentAlias = "ZauberCMS.Textbox" }, "False"));
        Assert.False(PropertyPatterns.IsMissing(featured, "True"));
    }
}

/// <summary>The rating: cleared is empty (ZA-852), read-only as stars named "4 of 5 stars".</summary>
public class RatingPropertyVisualStateTests
{
    [Fact]
    public void Default_is_the_stars_named_by_the_property()
    {
        using var context = new AdminTestContext();
        var cut = new EditorHost("Client rating").Render<RatingProperty>(context, "4", "{\"AmountOfStars\":5}");
        // The stars themselves are named by the property, not only the group round them
        Assert.Equal("Client rating", cut.Find(".rz-rating").GetAttribute("aria-label"));
        Assert.Contains("zauber-rating", cut.Find(".rz-rating").ClassList);
    }

    [Fact]
    public void Cleared_is_empty_so_a_required_rating_needs_a_star()
    {
        using var context = new AdminTestContext();
        var host = new EditorHost("Client rating");
        var cut = host.Render<RatingProperty>(context, "4", "{\"AmountOfStars\":5}");
        // The first button clears the stars
        cut.Find(".rz-rating .rzi-ban").ParentElement!.Click();
        Assert.Equal([string.Empty], host.Values);
    }

    [Fact]
    public void Read_only_is_the_stars_to_read()
    {
        using var context = new AdminTestContext();
        var cut = new EditorHost("Client rating").Render<RatingProperty>(context, "4", "{\"AmountOfStars\":5}", readOnly: true);
        var shown = cut.Find(".zauber-ro[role=img]");
        Assert.Equal("4 of 5 stars", shown.GetAttribute("aria-label"));
        Assert.Equal(5, shown.QuerySelectorAll(".zauber-ro-stars .rzi").Length);
        Assert.Single(shown.QuerySelectorAll(".zauber-ro-stars .rzi.is-off"));
        Assert.Empty(cut.FindAll(".rz-rating"));
    }
}
