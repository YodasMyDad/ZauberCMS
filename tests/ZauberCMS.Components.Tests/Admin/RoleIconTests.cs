using ZauberCMS.Core.Installer.Services;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// Roadmap R2.14 (RV-21): each role shows its own icon in the Users tree; the installer gives the roles it makes theirs
/// (Admin, and the starting role when it is the standard Member one), and a role with none shows <c>shield_person</c>.
/// </summary>
public class RoleIconTests
{
    [Theory]
    [InlineData("Admin", "admin_panel_settings")]
    [InlineData("Member", "badge")]
    [InlineData("Clients", null)]
    public void R2_14_the_installer_gives_its_roles_their_icons(string role, string? icon) =>
        Assert.Equal(icon, InstallService.SeededRoleIcon(role));

    [Fact]
    public void R2_14_a_role_without_an_icon_shows_shield_person()
    {
        var withNone = ZauberCMS.Components.Admin.UsersSection.Navigation.UsersSectionTree.RoleNode(
            new ZauberCMS.Core.Membership.Models.Role { Name = "Clients" });
        var withOne = ZauberCMS.Components.Admin.UsersSection.Navigation.UsersSectionTree.RoleNode(
            new ZauberCMS.Core.Membership.Models.Role { Name = "Editor", Icon = "edit_note" });
        Assert.Equal(("shield_person", "edit_note"), (withNone.Icon, withOne.Icon));
        // The node is the Role branch type (so its items, Delete, show) and opens the role's users list
        Assert.Equal(typeof(ZauberCMS.Core.Membership.Models.Role), withOne.BranchType);
        Assert.StartsWith(ZauberCMS.Core.Urls.AdminUsersList + "/", withOne.Url);
    }
}
