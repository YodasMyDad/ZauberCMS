using System.Globalization;
using ZauberCMS.Components.Editors.Components;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// ZA-660: the place between two blocks moves its add button to where the pointer is. Its position was written in the
/// admin's language, so a pointer offset with a fraction became "120,5px" in French or German: not CSS, and the
/// button stayed where it was. It is written the invariant way, as the image cropper's positions are (D244).
/// </summary>
public class BlockListDropZoneTests
{
    [Fact]
    public void ZA660_the_add_button_s_position_is_written_the_invariant_way_in_any_admin_language()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");

            Assert.Equal("--zc-drop-zone-x: 120.5px", BlockListDropZone.IconPosition(120.5));
            Assert.Equal("--zc-drop-zone-x: 16px", BlockListDropZone.IconPosition(16));
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }

        // The button is placed with it, not with the number written in the markup
        var markup = File.ReadAllText(Path.Combine(RepositoryRoot(), "ZauberCMS.Components", "Editors", "Components",
            "BlockListDropZone.razor"));
        Assert.Contains("<span class=\"drop-zone-icon\" style=\"@IconPosition(IconLeftPosition)\">", markup);
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ZauberCMS.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("ZauberCMS.sln not found above the test output.");
    }
}
