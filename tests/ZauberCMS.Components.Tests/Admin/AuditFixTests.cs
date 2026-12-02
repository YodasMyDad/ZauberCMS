using System.Globalization;
using ZauberCMS.Components.Admin.SettingsSection.Dialogs;
using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Languages.Models;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>What the Phase 10i audit found and fixed in the admin's screens (ZA-313, ZA-315).</summary>
public class AuditFixTests
{
    [Fact]
    public void ZA313_a_new_language_is_saved_without_an_id_so_the_service_creates_it()
    {
        var french = CultureInfo.GetCultureInfo("fr-FR");

        var created = CreateLanguage.SaveParameters(null, french);
        var edited = CreateLanguage.SaveParameters(new Language { Id = Guid.NewGuid() }, french);

        // An id is "edit this language": a made-up one was refused as a language that does not exist
        Assert.Null(created.Id);
        Assert.Same(french, created.CultureInfo);
        Assert.NotNull(edited.Id);
    }

    [Fact]
    public async Task ZA315_a_content_type_s_property_row_takes_the_theme_s_colours()
    {
        var html = await AdminRenderer.RenderAsync<PropertyEditor>(_ => { }, new Dictionary<string, object?>
        {
            [nameof(PropertyEditor.Property)] = new PropertyType { Name = "Title", Alias = "title" },
            [nameof(PropertyEditor.ContentProperty)] = new TextProperty()
        });

        // Black text and Tailwind's gray-700 were unreadable on the dark theme's background
        Assert.Contains("title", html);
        Assert.DoesNotContain("color: #000", html);
        Assert.DoesNotContain("text-gray-700", html);
        // The alias is a button in the secondary text colour (R5.2: PropertyEditor.razor.css, .zauber-type-prop-alias;
        // it was the meta role's since Phase 10ui-2c)
        Assert.Matches("<button[^>]*class=\"[^\"]*zauber-type-prop-alias[^\"]*\"[^>]*>title</button>", html);
        var css = EditorPanelFixesTests.Source("Admin/Shared/PropertyEditor.razor.css");
        Assert.Matches(@"\.zauber-type-prop-alias\s*\{[^}]*color: var\(--zauber-color-text-secondary\);", css);
    }
}
