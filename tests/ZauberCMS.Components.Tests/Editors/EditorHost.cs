using Bunit;
using Microsoft.AspNetCore.Components;
using ZauberCMS.Components.Admin;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Validation;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// A property editor as the content page hosts it (R3.17's visual state tests, <c>&lt;Editor&gt;VisualStateTests</c>): in a
/// <see cref="DynamicContentProperty"/> named by its property, with the page's <see cref="FormValidation"/>, so its error
/// state is the one a refused save gives (a message for its field: the group's <c>data-zauber-invalid</c>,
/// <c>Host.AriaInvalid</c> and <c>Host.ValidationMessageId</c>) and its read-only state the recycle bin's.
/// Two ways in: <c>new EditorHost(name)</c> then <see cref="Render{TEditor}(BunitContext, string, string, bool)"/>
/// (E01–E06), or the one call <see cref="Render{TEditor}(BunitContext, string, string?, string, bool, bool)"/>, which
/// keeps the rendered host in <see cref="Rendered"/> (E07–E14).
/// </summary>
internal sealed class EditorHost
{
    public FormValidation Validation { get; } = new();
    public PropertyType Property { get; }

    /// <summary>The values the editor reported, in order.</summary>
    public List<string> Values { get; } = [];

    /// <summary>The values the editor reported, in order (<see cref="Values"/>).</summary>
    public List<string> Changes => Values;

    public string Field => ValidationFields.PropertyValue(Property.Id);

    /// <summary>The message the property shows in its error state ("{name} is required", as the page's check says).</summary>
    public string Message => $"{Property.Name} is required";

    /// <summary>
    /// The rendered host (a <c>CascadingValue</c> of the validation round the property), once
    /// <see cref="Render{TEditor}(BunitContext, string, string?, string, bool, bool)"/> made it.
    /// </summary>
    public IRenderedComponent<CascadingValue<FormValidation>> Rendered { get; private set; } = null!;

    public EditorHost(string name = "Title") => Property = new PropertyType { Name = name };

    /// <summary>Gives the property a message, as a refused save does, before or after the render.</summary>
    public void Refuse(string message) => Validation.AddFieldError(Field, message);

    public IRenderedComponent<CascadingValue<FormValidation>> Render<TEditor>(BunitContext context, string value,
        string settings = "{}", bool readOnly = false) =>
        context.Render<CascadingValue<FormValidation>>(p => p
            .Add(c => c.Value, Validation)
            .Add(c => c.IsFixed, true)
            .Add(c => c.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<DynamicContentProperty>(0);
                builder.AddComponentParameter(1, nameof(DynamicContentProperty.ComponentType), typeof(TEditor));
                builder.AddComponentParameter(2, nameof(DynamicContentProperty.PropertyName), Property.Name);
                builder.AddComponentParameter(3, nameof(DynamicContentProperty.ValidationField), Field);
                builder.AddComponentParameter(4, nameof(DynamicContentProperty.Property), Property);
                builder.AddComponentParameter(5, nameof(DynamicContentProperty.Value), value);
                builder.AddComponentParameter(6, nameof(DynamicContentProperty.Settings), settings);
                builder.AddComponentParameter(7, nameof(DynamicContentProperty.ReadOnly), readOnly);
                builder.AddComponentParameter(8, nameof(DynamicContentProperty.ValueChanged),
                    EventCallback.Factory.Create<string>(this, Values.Add));
                builder.CloseComponent();
            })));

    /// <summary>
    /// Renders <typeparamref name="TEditor"/> named <paramref name="name"/> with <paramref name="value"/>; when
    /// <paramref name="invalid"/>, the property has <see cref="Message"/> before the render.
    /// </summary>
    public static EditorHost Render<TEditor>(BunitContext context, string name, string? value = null, string settings = "",
        bool invalid = false, bool readOnly = false)
    {
        var host = new EditorHost(name);
        if (invalid)
        {
            host.Refuse(host.Message);
        }

        host.Rendered = host.Render<TEditor>(context, value ?? string.Empty, settings, readOnly);
        return host;
    }

    /// <summary>The property's group (named by the property), which holds the editor.</summary>
    public AngleSharp.Dom.IElement Group => Rendered.Find("[role=group]");

    /// <summary>The id of the property's message, while it shows one.</summary>
    public string MessageId => Rendered.Find(".zauber-field-message").GetAttribute("id")!;
}
