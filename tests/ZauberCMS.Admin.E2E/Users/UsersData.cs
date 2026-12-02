using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Membership.Parameters;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Admin.E2E.Users;

/// <summary>Roles and users the Users tests make for themselves and delete when done, through the services.</summary>
internal static class UsersData
{
    /// <summary>
    /// A role with <paramref name="sections"/> and <paramref name="tabs"/>, each tab with text properties; one named
    /// "Company" is required (p11-d).
    /// </summary>
    public static Task<Role> CreateRoleAsync(AdminSite site, string name, string[] sections,
        params (string Tab, string[] Properties)[] tabs) => site.Data.AsAdministratorAsync(async sp =>
    {
        var role = new Role { Name = name };
        role.SetAllowedSections(sections);
        var order = 1;
        foreach (var (tabName, properties) in tabs)
        {
            var tab = new Tab { Name = tabName, SortOrder = order++ };
            role.Tabs.Add(tab);
            for (var i = 0; i < properties.Length; i++)
            {
                role.Properties.Add(new PropertyType
                {
                    Name = properties[i], Alias = properties[i].ToLowerInvariant(), TabId = tab.Id, SortOrder = i + 1,
                    IsRequired = properties[i] == "Company", Component = typeof(ZauberCMS.Components.Editors.TextProperty).FullName
                });
            }
        }

        var saved = await sp.GetRequiredService<IMembershipService>().SaveRoleAsync(new SaveRoleParameters { Role = role });
        Assert.True(saved.Success, $"The test's role {name} was not made");
        return saved.Entity!;
    });

    public static Task<Role?> RoleAsync(AdminSite site, Guid id) => site.Data.AsAdministratorAsync(sp =>
        sp.GetRequiredService<IMembershipService>().GetRoleAsync(new GetRoleParameters { Id = id }));

    public static Task DeleteRoleAsync(AdminSite site, Guid id) => site.Data.AsAdministratorAsync(async sp =>
    {
        var membership = sp.GetRequiredService<IMembershipService>();
        if (await membership.GetRoleAsync(new GetRoleParameters { Id = id }) != null)
        {
            Assert.True((await membership.DeleteRoleAsync(new DeleteRoleParameters { Id = id })).Success, "The test's role was not deleted");
        }

        return true;
    });

    public static Task DeleteUserIfThereAsync(AdminSite site, Guid id) => site.Data.AsAdministratorAsync(async sp =>
    {
        var membership = sp.GetRequiredService<IMembershipService>();
        if (await membership.GetUserAsync(new GetUserParameters { Id = id, Cached = false }) != null)
        {
            Assert.True((await membership.DeleteUserAsync(new DeleteUserParameters { Id = id })).Success, "The test's user was not deleted");
        }

        return true;
    });
}
