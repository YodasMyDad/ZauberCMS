using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Validation;

namespace ZauberCMS.Components.Admin.ContentSection;

/// <summary>
/// The property form of one item in the content editor (UI redesign R4.10d, taken out of <c>ContentEditor</c>): its
/// content type's tabs (its compositions' too, D300), every property it shows, the item's value for each, the tab
/// shown, and the validation its fields' messages are in. The editor has one for the page or block it edits, and a
/// block panel a second for the block's settings row (its Content | Settings views, bl-20), both drawn the one way
/// (guide §6.14).
/// </summary>
internal sealed class ContentPropertyForm(FormValidation validation, string idPrefix)
{
    /// <summary>The item whose values the form edits (the editor's working copy, or the block's settings row).</summary>
    public Content? Item { get; private set; }

    /// <summary>The item's content type.</summary>
    public ContentType? Type { get; private set; }

    /// <summary>The type's tabs and its compositions', in the content type page's order (D300, D330).</summary>
    public List<Tab> OrderedTabs { get; private set; } = [];

    /// <summary>Every property the item has: the type's own and its compositions' (the one rule, COMP-8).</summary>
    public List<PropertyType> Properties { get; private set; } = [];

    /// <summary>The item's value of each property, by the property's id.</summary>
    public Dictionary<Guid, ContentPropertyValue> Values { get; private set; } = new();

    /// <summary>The tab shown, by its place among <see cref="VisibleTabs"/>.</summary>
    public int SelectedTabIndex { get; set; }

    /// <summary>The validation the form's fields, its tabs' counts and its summary read.</summary>
    public FormValidation Validation { get; } = validation;

    /// <summary>The tabs' id: Radzen names each tab "&lt;id&gt;-tabpanel-&lt;index&gt;-label", which labels its card.</summary>
    public string TabsId { get; } = $"{idPrefix}{Guid.NewGuid():N}";

    /// <summary>The tabs the form shows (not the System tab), by sort order.</summary>
    public List<Tab> VisibleTabs => OrderedTabs.Where(x => !x.IsSystemTab).OrderBy(x => x.SortOrder).ToList();

    /// <summary>The id of the label of the tab at <paramref name="index"/>, which names its card.</summary>
    public string TabLabelId(int index) => $"{TabsId}-tabpanel-{index}-label";

    /// <summary>A property of the item's type: one of a composition's is the composition's (TabPropertyOrder, D300).</summary>
    public bool IsOwnProperty(PropertyType property) => Type?.IsComposition == true || !property.IsFromComposition;

    /// <summary>The validation keys of the fields on <paramref name="tab"/>.</summary>
    public List<string> PropertyValueFields(Tab tab) => Properties
        .Where(x => x.TabAlias == tab.Alias)
        .Select(x => ValidationFields.PropertyValue(x.Id))
        .ToList();

    /// <summary>True when one of the form's fields has the validation key <paramref name="field"/>.</summary>
    public bool HasField(string field) => Properties.Exists(p => ValidationFields.PropertyValue(p.Id) == field);

    /// <summary>The property whose field has the validation key <paramref name="field"/>, or null.</summary>
    public PropertyType? PropertyOf(string field) =>
        Properties.FirstOrDefault(p => ValidationFields.PropertyValue(p.Id) == field);

    /// <summary>
    /// Reads <paramref name="type"/>'s tabs and properties with its compositions', and gives <paramref name="item"/> a
    /// value for each property it shows (none for one the type no longer has).
    /// </summary>
    public async Task LoadAsync(IContentService contentService, Content item, ContentType type)
    {
        ArgumentNullException.ThrowIfNull(contentService);
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(type);

        Item = item;
        Type = type;

        // The type's own properties; then its compositions', each once, by the one rule (COMP-8, COMP-10). The type as it
        // is now: a reload kept the compositions it had, their tabs shown empty (ZA-482)
        Properties = type.ContentProperties;
        var compositions = new List<ContentType>();
        if (!type.IsComposition && type.CompositionIds.Count > 0)
        {
            // The type's compositions, not the 100 updated last: one past them left its properties off (ZA-450)
            var found = await contentService.QueryContentTypesAsync(TabPropertyOrder.CompositionsOf(type));

            // In the type's order, as the content type page has them: it decides between two compositions' equal sort
            // orders (D300)
            compositions = TabPropertyOrder.InTypeOrder(found.Items, type);
            TabPropertyOrder.TakeEffectiveProperties(type, compositions);
        }

        // The type's own tabs and its compositions', in the order the content type page has them (D300, D330)
        OrderedTabs = TabPropertyOrder.MergedTabs(type, compositions);

        // A value of a property the type no longer has goes; a property with no value yet gets an empty one
        item.PropertyData.RemoveAll(value => !Properties.Exists(p => p.Id == value.ContentTypePropertyId));
        foreach (var property in Properties)
        {
            if (!item.PropertyData.Exists(x => x.ContentTypePropertyId == property.Id))
            {
                item.PropertyData.Add(new ContentPropertyValue
                {
                    ContentTypePropertyId = property.Id,
                    Alias = property.Alias!,
                    ContentId = item.Id
                });
            }
        }

        item.InvalidateContentValuesCache();
        Values = item.PropertyData.ToDictionary(x => x.ContentTypePropertyId, x => x);
    }

    /// <summary>A field's new value: kept on the item at once, so a preview or a nested list reads it.</summary>
    public void Update(Guid propertyId, string value)
    {
        var property = Item?.PropertyData.FirstOrDefault(p => p.ContentTypePropertyId == propertyId);
        if (property == null)
        {
            return;
        }

        property.Value = value;
        property.DateUpdated = DateTime.UtcNow;

        // The cached values, so GetValue() reads the new one: a nested block list changes them in memory
        Item!.InvalidateContentValuesCache();
    }

    /// <summary>Shows the first tab with a field that has a message; false when none has one.</summary>
    public bool SelectFirstInvalidTab()
    {
        var tabs = VisibleTabs;
        for (var i = 0; i < tabs.Count; i++)
        {
            if (Validation.IsInvalid(PropertyValueFields(tabs[i])))
            {
                SelectedTabIndex = i;
                return true;
            }
        }

        return false;
    }

    /// <summary>Shows the tab <paramref name="field"/> is on; false when it is not one of the form's fields.</summary>
    public bool ShowField(string field)
    {
        var tabs = VisibleTabs;
        for (var i = 0; i < tabs.Count; i++)
        {
            if (PropertyValueFields(tabs[i]).Contains(field))
            {
                SelectedTabIndex = i;
                return true;
            }
        }

        return false;
    }
}
