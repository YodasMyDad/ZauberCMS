using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Sections.Interfaces;

namespace ZauberCMS.Components.Admin.Layout;

/// <summary>
/// The nav items the signed-in user may use (an <see cref="ISectionNav"/> that carries <c>[Authorize]</c> only for users
/// who pass it, Roadmap D70), read once for the layout and shared by the sidebar's head (<see cref="SectionSidebarHead"/>)
/// and its captions (<see cref="SectionTrees"/>), so both show the same nav groups: a group with no item left is not
/// shown, and the head carries the "…" and "+" when one group is shown (ZA-723). <see cref="SectionLayout"/> cascades
/// one; a component without it reads its own.
/// </summary>
internal sealed class SectionNavigation
{
    private Task<IReadOnlyList<ISectionNav>>? _usable;

    /// <summary>The nav items the user may use, of every section; read on the first call.</summary>
    public Task<IReadOnlyList<ISectionNav>> UsableNavItemsAsync(ExtensionManager extensionManager,
        AuthenticationStateProvider authenticationStateProvider, IAuthorizationService authorizationService,
        IAuthorizationPolicyProvider policyProvider)
    {
        // A read that failed is read again (the navigation's Try again)
        if (_usable is { IsFaulted: true } or { IsCanceled: true })
        {
            _usable = null;
        }

        return _usable ??= ReadAsync(extensionManager, authenticationStateProvider, authorizationService, policyProvider);
    }

    private static async Task<IReadOnlyList<ISectionNav>> ReadAsync(ExtensionManager extensionManager,
        AuthenticationStateProvider authenticationStateProvider, IAuthorizationService authorizationService,
        IAuthorizationPolicyProvider policyProvider)
    {
        var user = (await authenticationStateProvider.GetAuthenticationStateAsync()).User;
        var usable = new List<ISectionNav>();
        foreach (var navItem in extensionManager.GetInstances<ISectionNav>(true).Values)
        {
            if (await AdminExtensionAccess.MayUseAsync(navItem.GetType(), user, authorizationService, policyProvider))
            {
                usable.Add(navItem);
            }
        }

        return usable;
    }

    /// <summary>
    /// The nav groups of the section <paramref name="sectionAlias"/> that have an item of <paramref name="usable"/>, in
    /// their order, each with its items in theirs.
    /// </summary>
    public static IReadOnlyList<ShownNavGroup> ShownGroups(ExtensionManager extensionManager, string? sectionAlias,
        IReadOnlyList<ISectionNav> usable) =>
        SectionSidebarHead.SectionNavGroupsOf(extensionManager, sectionAlias)
            .Select(group => new ShownNavGroup(group, usable
                .Where(item => string.Equals(item.SectionNavGroupAlias, group.Alias, StringComparison.Ordinal))
                .OrderBy(item => item.SortOrder)
                .ToList()))
            .Where(group => group.Items.Count > 0)
            .ToList();
}

/// <summary>A nav group the sidebar shows, with its nav items.</summary>
internal sealed record ShownNavGroup(ISectionNavGroup Group, IReadOnlyList<ISectionNav> Items);
