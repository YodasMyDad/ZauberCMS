using System.Text.RegularExpressions;
using Blazored.Modal.Services;
using Microsoft.Extensions.DependencyInjection;
using Radzen;
using ZauberCMS.Components.Editors.Settings;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Plugins;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The Radzen rich text editor's settings (<c>editor-settings/f10-n</c>; UI redesign R5.15, B6-R2): the Images row,
/// the switch for the Insert image tool, was left out with its text in English only, so the tool could not be turned
/// off. It is in the form, in the admin's language, and its switch is named by the row.
/// </summary>
public class RichTextEditorSettingsTests
{
    [Fact]
    public async Task Images_row_is_localised()
    {
        var html = await AdminRenderer.RenderAsync<RichTextEditorSettings>(services =>
        {
            services.AddRadzenComponents();
            services.AddSingleton<ExtensionManager>();
            services.AddSingleton(Fake<IModalService>.Create((method, _) =>
                throw new InvalidOperationException($"{method.Name} was not expected")));
        }, new Dictionary<string, object?> { [nameof(RichTextEditorSettings.SettingsModel)] = """{"AllowImages":false}""" });

        // The row's label (from editors_rteImages) names the switch, and its help is editors_rteImagesInfo
        Assert.Matches("<label [^>]*for=\"rteSettingsAllowImages\"[^>]*>Images<", html);
        Assert.Contains("Insert an image from the media library.", html);
        Assert.DoesNotContain("requires upload config", html);

        // The stored value is shown: off
        var input = Regex.Match(html, "<input [^>]*name=\"rteSettingsAllowImages\"[^>]*>").Value;
        Assert.NotEmpty(input);
        Assert.Contains("aria-checked=\"false\"", input);
    }
}
