using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using ZauberCMS.Components.Admin.StructureSection.Dialogs;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Localization;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// <see cref="IContentProperty.Category"/> (UI redesign R5.14, Lee's B10; RV-10): a default member, so a site's or a
/// plugin's editor written before it still compiles and is listed in Common; one that names a group of its own is
/// listed under it as written, and one that names a built-in group joins it.
/// </summary>
public class ContentPropertyCategoryTests
{
    [Fact]
    public void Editor_without_category_is_in_Common()
    {
        var text = Text();

        // Written before Category: it compiles, and it is in Common
        IContentProperty plugin = new PluginEditor();
        Assert.Equal("Common", plugin.Category);
        Assert.Equal("Common", EditorCategories.NameOf(plugin, text));

        // A group of its own, as written; a built-in group by its id, in the admin's language
        Assert.Equal("Commerce", EditorCategories.NameOf(new GroupedEditor(" Commerce "), text));
        Assert.Equal("Rich content", EditorCategories.NameOf(new GroupedEditor("richcontent"), text));
        Assert.Equal("Common", EditorCategories.NameOf(new GroupedEditor(""), text));

        // ZauberCMS's own editors say theirs (RV-10)
        Assert.Equal("Common", ((IContentProperty)new TextProperty()).Category);
        Assert.Equal("Lists", ((IContentProperty)new CheckboxListProperty()).Category);
        Assert.Equal("Media", ((IContentProperty)new MediaPickerProperty()).Category);
        Assert.Equal("Pickers", ((IContentProperty)new ContentPickerProperty()).Category);
        Assert.Equal("RichContent", ((IContentProperty)new TinyMceProperty()).Category);
        Assert.Equal("Structure", ((IContentProperty)new NavigationProperty()).Category);
    }

    private static IStringLocalizer<ZauberText> Text()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        AdminRenderer.AddImportedServices(services);
        return services.BuildServiceProvider().GetRequiredService<IStringLocalizer<ZauberText>>();
    }

    // An editor written before Category: it does not implement it
    private class PluginEditor : IContentProperty
    {
        public string Name => "Plugin editor";
        public string Alias => "Plugin.Editor";
        public string Description => "A site's own editor";
        public string Icon => "extension";
        public Type? SettingsComponent { get; set; }
        public string? Value { get; set; }
        public EventCallback<string> ValueChanged { get; set; }
        public string? Settings { get; set; }
        public Content? Content { get; set; }
        public IModalService? ModalService { get; set; }
        public List<string> Scripts { get; set; } = [];
        public List<string> Styles { get; set; } = [];
        public bool FullWidth { get; set; }
    }

    // An editor that names its group
    private sealed class GroupedEditor(string category) : PluginEditor, IContentProperty
    {
        public string Category => category;
    }
}
