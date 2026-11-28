using Microsoft.Extensions.DependencyInjection;
using Radzen;
using ZauberCMS.Components.Admin.Layout;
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

    [Theory]
    [InlineData("material-dark", "material-dark")]
    [InlineData("material", "material")]
    [InlineData("not-a-theme", null)]
    [InlineData("material-dark\"><script>", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void ZA319_the_admin_theme_cookie_is_used_only_when_it_names_one_of_Radzen_s_themes(string? cookie, string? theme)
    {
        Assert.Equal(theme, AdminTheme.FromCookie(cookie));
    }
}
