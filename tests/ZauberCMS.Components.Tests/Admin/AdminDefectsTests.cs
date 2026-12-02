using Microsoft.Extensions.DependencyInjection;
using Radzen;
using ZauberCMS.Components.Admin.MediaSection.Buttons;
using ZauberCMS.Components.Tests.Shared;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>Small admin defects the Phase 10i audit found, fixed in Phase 10m (ZA-319).</summary>
public class AdminDefectsTests
{
    [Fact]
    public async Task ZA319_at_the_media_root_create_folder_s_menu_is_never_empty()
    {
        // ParentId unset: the root (the service is never asked). Since R6.4 its menu offers Create media, the upload
        // panel at the top level (media/g06-d), so it is never the empty menu ZA-319 removed
        var html = await AdminRenderer.RenderAsync<CreateMediaButtons>(services => services.AddRadzenComponents());

        Assert.Contains("Create folder", html);
        Assert.Contains("rz-splitbutton", html);
        Assert.Contains("aria-label=\"More create options\"", html);
    }

    // The theme cookie's values (ZA-319) moved to Radzen's Standard theme: AdminThemeTests.Old_cookie_maps_to_standard
}
