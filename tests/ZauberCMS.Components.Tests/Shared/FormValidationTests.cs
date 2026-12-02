using FluentValidation.Results;
using Microsoft.AspNetCore.Components;
using ZauberCMS.Components.Admin;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Validation;
using ZauberCMS.Core.Shared.Validation.Models;

namespace ZauberCMS.Components.Tests.Shared;

/// <summary>
/// Validation next to the field (Roadmap D230–D233, ZP-023): a form's messages go under the fields it shows, the rest
/// to its summary; an input is marked invalid and described by its message; a property editor's group too.
/// </summary>
public class FormValidationTests
{
    [Fact]
    public void A_message_for_a_field_the_form_shows_leaves_the_summary()
    {
        var validation = new FormValidation();
        validation.Show("Name");
        validation.Add(new ValidateResult()
            .AddError("About the whole page")
            .AddFieldError("Name", "Enter a name")
            .AddFieldError("SiteField", "A site's validator, about a field this form has no box for"));

        Assert.True(validation.HasErrors);
        Assert.Equal(["Enter a name"], validation.MessagesFor("Name"));
        Assert.Equal(1, validation.InvalidShownFieldCount);
        // Nothing is lost: the field the form does not show is in the summary
        Assert.Equal(["About the whole page", "A site's validator, about a field this form has no box for"],
            validation.SummaryMessages);

        validation.Hide("Name");
        Assert.Contains("Enter a name", validation.SummaryMessages);
    }

    [Fact]
    public void A_services_error_goes_under_its_field_only_when_the_form_shows_it()
    {
        var validation = new FormValidation();
        validation.Show("Url");
        var messages = new List<ResultMessage>
        {
            new("The URL is taken", ResultMessageType.Error, "Url"),
            new("Somebody else saved it", ResultMessageType.Error),
            new("Not shown here", ResultMessageType.Error, "Alias"),
            new("A warning about the URL", ResultMessageType.Warning, "Url")
        };

        var others = validation.Add(messages);

        Assert.Equal(["The URL is taken"], validation.MessagesFor("Url"));
        // The rest is the caller's to show as before (a notification)
        Assert.Equal(["Somebody else saved it", "Not shown here", "A warning about the URL"], others.Select(x => x.Message));
        Assert.Empty(validation.SummaryMessages);
    }

    [Fact]
    public void A_field_shown_twice_while_a_list_redraws_stays_shown_until_both_are_gone()
    {
        var validation = new FormValidation();
        validation.AddFieldError("Name", "Enter a name");
        validation.Show("Name");
        validation.Show("Name");

        validation.Hide("Name");
        Assert.Empty(validation.SummaryMessages);

        validation.Hide("Name");
        validation.Hide("Name");
        Assert.Equal(["Enter a name"], validation.SummaryMessages);
    }

    [Fact]
    public void A_services_error_for_a_field_on_a_tab_not_drawn_is_kept_for_that_tab()
    {
        // Radzen draws a server-rendered tab only when it is open: the content type page names its properties
        var validation = new FormValidation();
        var property = ValidationFields.PropertyName(Guid.NewGuid());

        var others = validation.Add([new ResultMessage("Alias used twice", ResultMessageType.Error, property)], [property]);

        Assert.Empty(others);
        Assert.True(validation.IsInvalid(property));
        Assert.Equal(1, validation.InvalidFieldCount([property]));
    }

    [Fact]
    public void An_input_is_invalid_and_described_by_its_message_only_while_it_has_one()
    {
        var validation = new FormValidation();
        // Both keys always, null while valid (Blazor leaves them out): a Radzen input would keep the last ones otherwise
        Assert.All(validation.InputAttributes("redirectFromUrl", "FromUrl").Values, Assert.Null);
        Assert.Equal("hint", validation.InputAttributes("redirectFromUrl", "FromUrl", "hint")["aria-describedby"]);

        validation.AddFieldError("FromUrl", "From url must start with /");
        var attributes = validation.InputAttributes("redirectFromUrl", "FromUrl", "hint");

        Assert.Equal("true", attributes["aria-invalid"]);
        Assert.Equal("redirectFromUrl-error hint", attributes["aria-describedby"]);
        Assert.Equal("redirectFromUrl-error", FormValidation.MessageId("redirectFromUrl"));

        validation.ClearField("FromUrl");
        Assert.False(validation.IsInvalid("FromUrl"));
        Assert.Null(validation.InputAttributes("redirectFromUrl", "FromUrl")["aria-invalid"]);
    }

    [Fact]
    public void A_fluent_validation_result_is_keyed_by_its_property_name()
    {
        var validation = new FormValidation();
        validation.Add(new ValidationResult([
            new ValidationFailure("User.UserName", "Enter a user name"),
            new ValidationFailure(string.Empty, "Validation could not run")
        ]));

        Assert.Equal(["Enter a user name"], validation.MessagesFor("User.UserName"));
        Assert.Contains("Validation could not run", validation.SummaryMessages);
    }

    [Fact]
    public void The_focus_is_asked_for_only_when_there_is_a_message_and_once()
    {
        var validation = new FormValidation();
        var changes = 0;
        validation.Changed += () => changes++;

        validation.FocusFirstError();
        Assert.False(validation.TakeFocusRequest());

        validation.AddError("Wrong");
        validation.FocusFirstError();
        Assert.True(validation.TakeFocusRequest());
        Assert.False(validation.TakeFocusRequest());

        validation.Clear();
        Assert.False(validation.HasErrors);
        Assert.Equal(3, changes);
    }

    [Fact]
    public void A_tabs_count_is_its_fields_with_a_message()
    {
        var validation = new FormValidation();
        validation.AddFieldError("a", "One");
        validation.AddFieldError("a", "Two");
        validation.AddFieldError("c", "Three");

        Assert.Equal(1, validation.InvalidFieldCount(["a", "b"]));
        Assert.Equal(2, validation.InvalidFieldCount(["a", "b", "c", "c"]));
        Assert.Equal(["One", "Two"], validation.MessagesFor("a"));
    }

    [Fact]
    public async Task A_field_message_is_under_its_input_with_the_id_the_input_points_at()
    {
        var validation = new FormValidation();
        validation.AddFieldError("Key", "You cannot leave key name empty");

        var html = await AdminRenderer.RenderAsync<FieldMessage>(_ => { }, new Dictionary<string, object?>
        {
            [nameof(FieldMessage.Validation)] = validation,
            [nameof(FieldMessage.For)] = "languageDictionaryKey",
            [nameof(FieldMessage.Field)] = "Key"
        });
        var empty = await AdminRenderer.RenderAsync<FieldMessage>(_ => { }, new Dictionary<string, object?>
        {
            [nameof(FieldMessage.Validation)] = new FormValidation(),
            [nameof(FieldMessage.For)] = "languageDictionaryKey",
            [nameof(FieldMessage.Field)] = "Key"
        });

        Assert.Contains("id=\"languageDictionaryKey-error\"", html);
        Assert.Contains("You cannot leave key name empty", html);
        Assert.DoesNotContain("languageDictionaryKey-error", empty);
    }

    [Fact]
    public async Task The_summary_counts_the_fields_shown_and_lists_the_other_messages()
    {
        var validation = new FormValidation();
        validation.Show("Name");
        validation.Show("Url");
        validation.AddFieldError("Name", "Enter a name");
        validation.AddFieldError("Url", "The URL is taken");
        validation.AddError("The page was changed by someone else");

        var html = await AdminRenderer.RenderAsync<FormErrorSummary>(_ => { }, new Dictionary<string, object?>
        {
            [nameof(FormErrorSummary.Validation)] = validation
        });
        var empty = await AdminRenderer.RenderAsync<FormErrorSummary>(_ => { }, new Dictionary<string, object?>
        {
            [nameof(FormErrorSummary.Validation)] = new FormValidation()
        });

        Assert.Contains("role=\"alert\"", html);
        Assert.Contains("2 fields need correcting before this can be saved.", html);
        Assert.Contains("<li>The page was changed by someone else</li>", html);
        Assert.DoesNotContain("Enter a name", html);
        // A live region from the start, empty until it has something to say
        Assert.Contains("role=\"alert\"", empty);
        Assert.DoesNotContain("need", empty);
    }

    // R3.8 (03-workspace-content-validation): given the form's fields, the summary lists each problem as its field's
    // label, a link to the message that describes the field, then its message, in the form's order, under the form's
    // own title for the number of problems; a message no listed field shows is an item of its own
    [Fact]
    public async Task R38_the_summary_lists_each_problem_as_a_link_to_its_field_under_the_form_s_title()
    {
        var validation = new FormValidation();
        validation.Show("Name", "nameBox");
        validation.Show("Summary", "summaryGroup");
        validation.Show("Hidden", "hiddenBox");
        validation.AddFieldError("Summary", "Add a summary.");
        validation.AddFieldError("Name", "Enter a name");
        validation.AddError("The page was changed by someone else");
        IReadOnlyList<FormErrorSummaryField> Fields() =>
            [new("Name", "Name"), new("Summary", "SEO › Summary"), new("Hidden", "Hidden")];

        var html = await AdminRenderer.RenderAsync<FormErrorSummary>(_ => { }, new Dictionary<string, object?>
        {
            [nameof(FormErrorSummary.Validation)] = validation,
            [nameof(FormErrorSummary.Fields)] = (Func<IReadOnlyList<FormErrorSummaryField>>)Fields,
            [nameof(FormErrorSummary.Title)] = (Func<int, string>)(count => $"Fix {count} problems before publishing")
        });

        Assert.Contains("<p class=\"zauber-form-errors-fields\">Fix 3 problems before publishing</p>", html);
        var name = html.IndexOf("<a href=\"#nameBox-error\"", StringComparison.Ordinal);
        var summary = html.IndexOf("<a href=\"#summaryGroup-error\"", StringComparison.Ordinal);
        Assert.True(name > 0 && summary > name, html);
        Assert.Contains(">Name</a>: Enter a name</li>", html);
        Assert.Contains(">SEO &#x203A; Summary</a>: Add a summary.</li>", html);
        Assert.Contains("<li>The page was changed by someone else</li>", html);
        Assert.DoesNotContain("Hidden", html);
        Assert.Contains("zauber-form-errors-icon", html);
    }

    [Fact]
    public async Task A_property_editor_with_a_message_is_marked_and_its_input_described_by_it()
    {
        var validation = new FormValidation();
        var field = ValidationFields.PropertyValue(Guid.NewGuid());
        validation.AddFieldError(field, "Title is required");

        var html = await RenderPropertyAsync(validation, field);
        var valid = await RenderPropertyAsync(new FormValidation(), field);

        Assert.Contains("data-zauber-invalid=\"true\"", html);
        Assert.Contains("Title is required", html);
        var messageId = System.Text.RegularExpressions.Regex.Match(html, "id=\"(zauberProperty[0-9a-f]+-error)\"").Groups[1].Value;
        Assert.NotEmpty(messageId);
        // The group and the text editor's own input point at the message
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Count(html, $"aria-describedby=\"{messageId}\""));
        Assert.Contains("aria-invalid=\"true\"", html);
        Assert.DoesNotContain("data-zauber-invalid", valid);
        Assert.DoesNotContain("aria-invalid", valid);
    }

    private static Task<string> RenderPropertyAsync(FormValidation validation, string field) =>
        AdminRenderer.RenderAsync<CascadingValue<FormValidation>>(_ => { }, new Dictionary<string, object?>
        {
            [nameof(CascadingValue<FormValidation>.Value)] = validation,
            [nameof(CascadingValue<FormValidation>.IsFixed)] = true,
            [nameof(CascadingValue<FormValidation>.ChildContent)] = (RenderFragment)(builder =>
            {
                builder.OpenComponent<DynamicContentProperty>(0);
                builder.AddComponentParameter(1, nameof(DynamicContentProperty.ComponentType), typeof(TextProperty));
                builder.AddComponentParameter(2, nameof(DynamicContentProperty.PropertyName), "Title");
                builder.AddComponentParameter(3, nameof(DynamicContentProperty.ValidationField), field);
                builder.CloseComponent();
            })
        });
}
