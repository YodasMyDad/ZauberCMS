using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.DataSources;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Components.Editors.Settings;
using ZauberCMS.Components.Tests.Accessibility;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Plugins;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The checkbox, dropdown and radio button lists' settings, their Data view (UI redesign R5.5; mock-ups
/// <c>editor-settings/f10-j</c>, <c>f10-j-b</c>; RV-39): it opened on Manual data whatever was saved, so a saved data
/// source looked lost; and saving Manual data kept the data source, which still won over the items the editor typed
/// (<c>ListPropertyBaseComponent</c> reads the source first). These tests set the assemblies discovery scans (a static
/// list, for the site's data sources), so they run on their own.
/// </summary>
[Collection(ScannedAssembliesCollection.Name)]
public class ListPropertySettingsTests
{
    private static readonly string Countries = typeof(CountriesDataSource).FullName!;

    [Fact]
    public void Saved_data_source_reopens_selected()
    {
        WithForm(new ListPropertySettingsModel { DataSource = Countries }, (form, _) =>
        {
            ShowData(form);

            // The Datasource choice is the one shown, the source chosen, with its own description under it
            Assert.Equal("Datasource", form.Find(".zauber-list-source .rz-state-active").TextContent.Trim());
            Assert.Contains("Countries data", form.Find(".zauber-list-datasource .rz-dropdown").TextContent);
            Assert.False(string.IsNullOrWhiteSpace(form.Find("#listSettingsDataSourceHelp").TextContent));
            Assert.Empty(form.FindAll(".zauber-list-items"));
        });

        // Nothing saved: Manual data, the items' rows with the new item and Add item last
        WithForm(new ListPropertySettingsModel(), (form, _) =>
        {
            ShowData(form);
            Assert.Equal("Manual data", form.Find(".zauber-list-source .rz-state-active").TextContent.Trim());
            Assert.Contains("Add item", form.Find(".zauber-list-item.is-add").TextContent);
        });
    }

    [Fact]
    public void Manual_save_clears_data_source()
    {
        var saved = new ListPropertySettingsModel
        {
            DataSource = Countries,
            Items = [new DataListItem { Name = "Red", Value = "red" }]
        };
        WithForm(saved, (form, changes) =>
        {
            ShowData(form);
            form.FindAll(".zauber-list-source button").Single(b => b.TextContent.Trim() == "Manual data").Click();

            // The item kept, a new one typed and not added yet is kept too, and one with no name is left out
            Assert.Equal("Red", form.FindAll(".zauber-list-item:not(.is-add):not(.zauber-list-items-head) input")[0].GetAttribute("value"));
            form.Find("input[aria-label='New name']").Input("Blue");
            form.Find("input[aria-label='New value']").Input("blue");
            form.Find("form").Submit();

            var stored = JsonSerializer.Deserialize<ListPropertySettingsModel>(changes.Single())!;
            Assert.True(string.IsNullOrEmpty(stored.DataSource), "Saving Manual data kept the data source, which wins over the items");
            Assert.Equal(["Red", "Blue"], stored.Items.Select(i => i.Name));
            Assert.Equal("blue", stored.Items[1].Value);
        });

        // Saved in Datasource, the source stays
        WithForm(saved, (form, changes) =>
        {
            ShowData(form);
            form.Find("form").Submit();
            Assert.Equal(Countries, JsonSerializer.Deserialize<ListPropertySettingsModel>(changes.Single())!.DataSource);
        });
    }

    // The Data view: the second tab in the panel's header band
    private static void ShowData(IRenderedComponent<ListPropertySettings> form) =>
        form.FindAll("[role=tab]").Single(t => t.TextContent.Trim() == "Data").Click();

    private static void WithForm(ListPropertySettingsModel settings,
        Action<IRenderedComponent<ListPropertySettings>, List<string>> test)
    {
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(TextProperty).Assembly]);
        try
        {
            using var context = new AdminTestContext();
            context.Services.AddSingleton<ExtensionManager>();
            var changes = new List<string>();
            var form = context.Render<ListPropertySettings>(p => p
                .Add(x => x.SettingsModel, JsonSerializer.Serialize(settings))
                .Add(x => x.ValueChanged, EventCallback.Factory.Create<string>(new object(), changes.Add)));
            test(form, changes);
        }
        finally
        {
            AssemblyManager.SetAssemblies(previous);
        }
    }
}
