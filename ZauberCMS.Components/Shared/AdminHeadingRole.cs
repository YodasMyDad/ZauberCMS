namespace ZauberCMS.Components.Shared;

/// <summary>
/// How an <see cref="AdminHeading"/> looks: one of the admin's three heading roles (Docs/AdminUI.md "Typography and
/// page layout", Roadmap D361). The role is the size; the heading's tag level is its place in the page's outline and
/// is chosen apart from it.
/// </summary>
public enum AdminHeadingRole
{
    /// <summary>A page's title, as a side panel's is (<c>.zauber-page-title</c>, 20px). Its default level is 1.</summary>
    Page,

    /// <summary>A box on a page (<c>.zauber-box-title</c>, 16px). Its default level is 2.</summary>
    Box,

    /// <summary>A group of fields inside a box or a side panel (<c>.zauber-group-title</c>, 14px). Its default level is 3.</summary>
    Group
}
