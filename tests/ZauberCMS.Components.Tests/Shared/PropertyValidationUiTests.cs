using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Radzen;
using ZauberCMS.Components.Admin;
using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Components.Admin.Shared.Dialogs;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Validation;

namespace ZauberCMS.Components.Tests.Shared;

/// <summary>
/// The admin side of a property's validation (Roadmap D271–D273): a value that does not match its pattern is marked as
/// it changes, the property row shows its pattern and the content type's message about it, and a refused save is one
/// notification.
/// </summary>
public class PropertyValidationUiTests
{
    [Fact]
    public async Task A_value_that_does_not_match_its_pattern_is_marked_as_soon_as_it_changes()
    {
        var property = new PropertyType
        {
            Name = "Postcode", ValidationPattern = "^[0-9]{4}$", ValidationPatternMessage = "Four digits"
        };
        var field = ValidationFields.PropertyValue(property.Id);
        var validation = new FormValidation();
        var values = new List<string>();
        await using var provider = Services();
        await using var renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        await renderer.RenderAsync<CascadingValue<FormValidation>>(new Dictionary<string, object?>
        {
            [nameof(CascadingValue<FormValidation>.Value)] = validation,
            [nameof(CascadingValue<FormValidation>.IsFixed)] = true,
            [nameof(CascadingValue<FormValidation>.ChildContent)] = (RenderFragment)(builder =>
            {
                builder.OpenComponent<DynamicContentProperty>(0);
                builder.AddComponentParameter(1, nameof(DynamicContentProperty.ComponentType), typeof(TextProperty));
                builder.AddComponentParameter(2, nameof(DynamicContentProperty.PropertyName), "Postcode");
                builder.AddComponentParameter(3, nameof(DynamicContentProperty.ValidationField), field);
                builder.AddComponentParameter(4, nameof(DynamicContentProperty.Property), property);
                builder.AddComponentParameter(5, nameof(DynamicContentProperty.ValueChanged),
                    EventCallback.Factory.Create<string>(this, values.Add));
                builder.CloseComponent();
            })
        });

        await renderer.RaiseAsync(Input(renderer), "onchange", new ChangeEventArgs { Value = "123" });
        Assert.Equal(["Four digits"], validation.MessagesFor(field));
        Assert.Equal("true", Input(renderer)["aria-invalid"]);

        await renderer.RaiseAsync(Input(renderer), "onchange", new ChangeEventArgs { Value = "1234" });
        Assert.False(validation.IsInvalid(field));
        // The page has every value, the one refused too: the save checks it again
        Assert.Equal(["123", "1234"], values);
        Assert.Empty(renderer.Errors);
    }

    [Fact]
    public async Task A_property_row_shows_its_pattern_and_the_types_message_about_it_under_its_button()
    {
        var property = new PropertyType { Name = "Email", ValidationPattern = PropertyPatterns.EmailAddress };
        var custom = new PropertyType { Name = "SKU", ValidationPattern = "^[A-Z]{3}[0-9]{2}$" };
        var validation = new FormValidation();
        validation.AddFieldError(ValidationFields.PropertyValidation(custom.Id), "The pattern of SKU is not valid");

        var preset = await RenderRowAsync(property, new FormValidation());
        var refused = await RenderRowAsync(custom, validation);
        var none = await RenderRowAsync(new PropertyType { Name = "Plain" }, new FormValidation());

        Assert.Contains("Pattern: Email address", preset);
        Assert.Contains("aria-label=\"Validation of Email\"", preset);
        Assert.DoesNotContain("data-zauber-invalid", preset);
        Assert.Contains("Pattern: ^[A-Z]{3}[0-9]{2}$", refused);
        Assert.Contains("data-zauber-invalid=\"true\"", refused);
        Assert.Contains("The pattern of SKU is not valid", refused);
        // The button is described by its message and its pattern
        Assert.Contains($"aria-describedby=\"propertyValidation{custom.Id:N}-error propertyValidationPattern{custom.Id:N}\"", refused);
        Assert.DoesNotContain("Pattern:", none);
    }

    [Theory]
    [InlineData(null, "none")]
    [InlineData("", "none")]
    [InlineData(PropertyPatterns.EmailAddress, "email")]
    [InlineData(PropertyPatterns.Number, "number")]
    [InlineData(PropertyPatterns.Url, "url")]
    [InlineData("^[A-Z]+$", "custom")]
    public void The_panel_shows_the_preset_a_pattern_is(string? pattern, string preset)
    {
        Assert.Equal(preset, PropertyValidationSettings.PresetOf(pattern));
    }

    [Fact]
    public void A_refused_save_is_one_notification_with_the_fields_to_correct_and_the_reasons_no_field_shows()
    {
        var notifications = new NotificationService();
        var text = Text();
        var validation = new FormValidation();
        validation.Show("Name");
        validation.Show("Url");
        validation.AddFieldError("Name", "Enter a name");
        validation.AddFieldError("Url", "The URL is taken");
        validation.AddError("A site's validator says no");

        notifications.ShowSaveRefused(validation, text,
            [new ResultMessage("Someone changed this page", ResultMessageType.Error)]);

        var shown = Assert.Single(notifications.Messages);
        Assert.Equal(NotificationSeverity.Error, shown.Severity);
        Assert.Equal("Not saved", shown.Summary);
        Assert.Equal(string.Join(Environment.NewLine, "2 fields need correcting before this can be saved.",
            "A site's validator says no", "Someone changed this page"), shown.Detail);
    }

    [Fact]
    public void A_refused_save_with_one_field_only_says_so()
    {
        var notifications = new NotificationService();
        var validation = new FormValidation();
        validation.Show("Name");
        validation.AddFieldError("Name", "Enter a name");

        notifications.ShowSaveRefused(validation, Text());

        Assert.Equal("One field needs correcting before this can be saved.", Assert.Single(notifications.Messages).Detail);
    }

    private static Task<string> RenderRowAsync(PropertyType property, FormValidation validation) =>
        AdminRenderer.RenderAsync<CascadingValue<FormValidation>>(services => services.AddRadzenComponents(), new Dictionary<string, object?>
        {
            [nameof(CascadingValue<FormValidation>.Value)] = validation,
            [nameof(CascadingValue<FormValidation>.IsFixed)] = true,
            [nameof(CascadingValue<FormValidation>.ChildContent)] = (RenderFragment)(builder =>
            {
                builder.OpenComponent<PropertyValidationSetting>(0);
                builder.AddComponentParameter(1, nameof(PropertyValidationSetting.Property), property);
                builder.AddComponentParameter(2, nameof(PropertyValidationSetting.RowName), property.Name);
                builder.CloseComponent();
            })
        });

    private static IStringLocalizer<ZauberText> Text()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        AdminRenderer.AddImportedServices(services);
        return services.BuildServiceProvider().GetRequiredService<IStringLocalizer<ZauberText>>();
    }

    private static RenderedElement Input(InteractiveRenderer renderer) =>
        renderer.Elements().Single(e => e.Name == "input");

    private static ServiceProvider Services() => AdminRenderer.CreateServices(services =>
    {
        services.AddSingleton<IErrorBoundaryLogger, NoErrorBoundaryLogger>();
        services.AddRadzenComponents();
    });

    private sealed class NoErrorBoundaryLogger : IErrorBoundaryLogger
    {
        public ValueTask LogErrorAsync(Exception exception) => ValueTask.CompletedTask;
    }
}
