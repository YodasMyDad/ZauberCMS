using Microsoft.AspNetCore.Identity;
using ZauberCMS.Core.Installer.Parameters;

namespace ZauberCMS.Core.Installer.Models;

/// <summary>
/// Everything the installer page needs to render one response. Public only because the installer's Razor
/// components are; it is not an extension point and may change between versions.
/// </summary>
public sealed class InstallerPageModel
{
    public InstallerStep Step { get; set; }

    /// <summary>Where the forms post to (the installer's own address, with the path base).</summary>
    public string FormAction { get; set; } = "/install";

    public string AntiforgeryFieldName { get; set; } = string.Empty;

    public string AntiforgeryToken { get; set; } = string.Empty;

    /// <summary>The address of the admin's font, which the installer serves (with the path base, URL-escaped).</summary>
    public string FontUrl { get; set; } = "/_content/Radzen.Blazor/fonts/InterVariable.woff2";

    /// <summary>The Content-Security-Policy nonce of this response, for the inline style and script.</summary>
    public string Nonce { get; set; } = string.Empty;

    /// <summary>The ZauberCMS version, shown small.</summary>
    public string? Version { get; set; }

    public List<string> Errors { get; set; } = [];

    /// <summary>The result of "Test connection".</summary>
    public DatabaseTestResult? TestResult { get; set; }

    public DatabaseSetupParameters Database { get; set; } = new();

    /// <summary>The name of the database the site already uses; set once the database step is behind us.</summary>
    public string? ConfiguredDatabase { get; set; }

    public DatabaseSetupResult? ManualConfiguration { get; set; }

    public InstallParameters Setup { get; set; } = new();

    /// <summary>The pane of the set-up form to open first: admin, site, starter or review.</summary>
    public string StartPane { get; set; } = "admin";

    /// <summary>
    /// Set when the database already has pages. The form then asks only for the administrator (Roadmap D500).
    /// </summary>
    public ExistingSite? ExistingSite { get; set; }

    public IReadOnlyList<InstallerOption> StarterKits { get; set; } = [];

    public IReadOnlyList<InstallerOption> Languages { get; set; } = [];

    /// <summary>The password rules of this site in words.</summary>
    public string PasswordRules { get; set; } = string.Empty;

    /// <summary>The site's Identity password rules for client-side step validation (ZA-1400).</summary>
    internal PasswordOptions PasswordOptions { get; set; } = new();

    /// <summary>
    /// Whether installation has completed (so message pages such as "Installed with warnings" mark every rail step done).
    /// </summary>
    internal bool IsInstalled { get; set; }

    /// <summary>
    /// The explicit theme from the admin's theme cookie (<c>"dark"</c> or <c>"light"</c>), or <c>null</c> to follow
    /// <c>prefers-color-scheme</c>.
    /// </summary>
    internal string? Theme { get; set; }

    public string? MessageTitle { get; set; }

    public List<string> MessageLines { get; set; } = [];

    /// <summary>Whether <see cref="MessageLines"/> are things that went wrong.</summary>
    public bool MessageIsProblem { get; set; }

    public string? MessageLinkText { get; set; }

    public string? MessageLinkUrl { get; set; }
}
