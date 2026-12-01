namespace ZauberCMS.Admin.E2E.Trees;

/// <summary>
/// The tree tests that add pages of their own (under Legal) and delete them when done: they run on their own, after the
/// tests that run in parallel, so a test that counts the sample site's pages (SmokeTests) or draws its screens never
/// sees theirs.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class TreeDataChangesCollection
{
    public const string Name = "Tree tests that add pages";
}
