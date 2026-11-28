namespace ZauberCMS.Components.Trees;

/// <summary>Names of the cascading values the trees read (Roadmap D155).</summary>
internal static class BaseTreeNames
{
    /// <summary>
    /// The heading of the admin nav group a tree is in (<c>SectionTrees</c> gives it): the accessible name of a tree
    /// that has none of its own.
    /// </summary>
    public const string NavGroupHeading = "ZauberNavGroupHeading";

    /// <summary>An id for a nav group's heading, from its alias: letters and digits only.</summary>
    public static string NavGroupHeadingId(string? alias) =>
        "zauber-navgroup-" + string.Concat((alias ?? string.Empty).Where(char.IsLetterOrDigit)).ToLowerInvariant();
}
