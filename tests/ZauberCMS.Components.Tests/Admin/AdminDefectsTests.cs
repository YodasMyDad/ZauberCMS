using Microsoft.Extensions.DependencyInjection;
using Radzen;
using ZauberCMS.Components.Admin.MediaSection.Buttons;
using ZauberCMS.Components.Tests.Shared;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>Small admin defects the Phase 10i audit found, fixed in Phase 10m (ZA-319).</summary>
public class AdminDefectsTests
{
    [Fact]
    public async Task ZA319_at_the_media_root_create_folder_is_a_plain_button_without_an_empty_menu()
    {
        // ParentId unset: the root, where there is nothing else to create (the service is never asked)
        var html = await AdminRenderer.RenderAsync<CreateMediaButtons>(services => services.AddRadzenComponents());

        Assert.Contains("Create Folder", html);
        Assert.DoesNotContain("rz-splitbutton", html);
    }

    // The theme cookie's values (ZA-319) moved to Radzen's Standard theme: AdminThemeTests.Old_cookie_maps_to_standard
}
