using Bunit;
using Microsoft.AspNetCore.Components;
using ZauberCMS.Components.Admin;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Validation;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// A property editor as the content page hosts it (R3.17's visual state tests): in a <see cref="DynamicContentProperty"/>
/// named by its property, with the page's <see cref="FormValidation"/>, so its error state is the one a refused save
/// gives (a message for its field) and its read-only state the recycle bin's.
/// </summary>
internal sealed class EditorHost
{
    public FormValidation Validation { get; } = new();
    public PropertyType Property { get; }
    public List<string> Values { get; } = [];
    public string Field => ValidationFields.PropertyValue(Property.Id);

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
}
