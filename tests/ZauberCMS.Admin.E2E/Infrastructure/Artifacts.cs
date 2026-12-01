using System.Diagnostics;
using System.Globalization;

namespace ZauberCMS.Admin.E2E.Infrastructure;

/// <summary>
/// Where the snapshot suite writes, chosen once per run. Screenshots and reports are artefacts for review, never
/// committed (Docs/ui-ux/UI-UX-GUIDE.md §14.3), and one run never writes into another's set:
/// <list type="bullet">
/// <item><c>ZAUBER_E2E_ARTIFACTS</c> names the folder (a relative path is from the repository root). It must be
/// empty or new, unless <c>ZAUBER_E2E_ARTIFACTS_OVERWRITE=1</c>: then the suite's own output there (its folders,
/// summaries and manifest) is deleted first, so no file of an earlier run is left in the set.</item>
/// <item>Unset: a new folder per run, <c>artifacts/e2e/&lt;yyyyMMdd-HHmmss&gt;-&lt;short commit&gt;</c> at the repository
/// root (gitignored).</item>
/// </list>
/// </summary>
public static class Artifacts
{
    public const string FolderVariable = "ZAUBER_E2E_ARTIFACTS";

    /// <summary>Set to 1 to let the suite replace its output in a <see cref="FolderVariable"/> folder that has files.</summary>
    public const string OverwriteVariable = "ZAUBER_E2E_ARTIFACTS_OVERWRITE";

    /// <summary>Set to 1 to run the suites that write artefacts (screenshots, axe and keyboard reports).</summary>
    public const string SnapshotsVariable = "ZAUBER_E2E_SNAPSHOTS";

    public static bool SnapshotsEnabled => Environment.GetEnvironmentVariable(SnapshotsVariable) == "1";

    public const string SkipReason =
        "The snapshot suite writes screenshots, axe and keyboard reports: set ZAUBER_E2E_SNAPSHOTS=1 to run it, and " +
        "ZAUBER_E2E_ARTIFACTS to a new or empty folder for them (default: a new folder under artifacts/e2e).";

    /// <summary>What the suite writes in its folder: replaced as a whole with <see cref="OverwriteVariable"/>.</summary>
    public static readonly string[] OwnOutput =
        ["screens", "axe", "keyboard", "failed", "axe-summary.json", "axe-summary.md", "keyboard-summary.txt", "manifest.json"];

    private static readonly Lazy<string> RunFolder = new(Resolve);

    /// <summary>This run's folder (created on first use).</summary>
    public static string Folder => RunFolder.Value;

    private static string Resolve()
    {
        var root = RepositoryRoot();
        if (Environment.GetEnvironmentVariable(FolderVariable) is not { Length: > 0 } configured)
        {
            var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            var commit = ShortCommit(root);
            var folder = Path.Combine(root, "artifacts", "e2e", commit == null ? stamp : $"{stamp}-{commit}");
            Directory.CreateDirectory(folder);
            return folder;
        }

        var chosen = Path.GetFullPath(Path.IsPathRooted(configured) ? configured : Path.Combine(root, configured));
        if (Directory.Exists(chosen) && Directory.EnumerateFileSystemEntries(chosen).Any())
        {
            if (Environment.GetEnvironmentVariable(OverwriteVariable) != "1")
            {
                throw new InvalidOperationException(
                    $"{FolderVariable} ({chosen}) is not empty, and a run never writes into another run's set. Choose " +
                    $"a new folder, or set {OverwriteVariable}=1 to replace the suite's output in it.");
            }

            foreach (var name in OwnOutput.Select(n => Path.Combine(chosen, n)))
            {
                if (Directory.Exists(name))
                {
                    Directory.Delete(name, recursive: true);
                }
                else if (File.Exists(name))
                {
                    File.Delete(name);
                }
            }
        }

        Directory.CreateDirectory(chosen);
        return chosen;
    }

    // The checked-out commit, for the folder's name; null without git
    private static string? ShortCommit(string root)
    {
        try
        {
            using var git = Process.Start(new ProcessStartInfo("git", "rev-parse --short HEAD")
            {
                WorkingDirectory = root,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            });
            if (git == null)
            {
                return null;
            }

            var output = git.StandardOutput.ReadToEnd().Trim();
            git.WaitForExit();
            return git.ExitCode == 0 && output.Length > 0 ? output : null;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null;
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
