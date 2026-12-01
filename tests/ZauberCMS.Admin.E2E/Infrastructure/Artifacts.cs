namespace ZauberCMS.Admin.E2E.Infrastructure;

/// <summary>
/// Where the snapshot suite writes: <c>ZAUBER_E2E_ARTIFACTS</c>, else <c>artifacts/e2e</c> at the repository root
/// (gitignored). Screenshots and reports are artefacts for review, never committed (Docs/ui-ux/UI-UX-GUIDE.md §14.3).
/// </summary>
public static class Artifacts
{
    public const string FolderVariable = "ZAUBER_E2E_ARTIFACTS";

    /// <summary>Set to 1 to run the suites that write artefacts (screenshots, axe and keyboard reports).</summary>
    public const string SnapshotsVariable = "ZAUBER_E2E_SNAPSHOTS";

    public static bool SnapshotsEnabled => Environment.GetEnvironmentVariable(SnapshotsVariable) == "1";

    public const string SkipReason =
        "The snapshot suite writes screenshots, axe and keyboard reports: set ZAUBER_E2E_SNAPSHOTS=1 to run it, and " +
        "ZAUBER_E2E_ARTIFACTS to the folder for them (default artifacts/e2e at the repository root).";

    public static string Folder
    {
        get
        {
            var folder = Environment.GetEnvironmentVariable(FolderVariable) is { Length: > 0 } configured
                ? Path.GetFullPath(configured)
                : Path.Combine(RepositoryRoot(), "artifacts", "e2e");
            Directory.CreateDirectory(folder);
            return folder;
        }
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ZauberCMS.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("ZauberCMS.sln not found above the test output.");
    }
}
