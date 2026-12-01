namespace ZauberCMS.Admin.E2E.Snapshots;

/// <summary>
/// The snapshot suite runs on its own: xUnit runs the other test classes first, in parallel, and this collection after
/// them with nothing beside it, so no other test changes the shared site while a screen is shot.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class SnapshotCollection
{
    public const string Name = "Admin snapshots";
}
