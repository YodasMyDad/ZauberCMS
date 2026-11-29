namespace ZauberCMS.Core.Settings;

public class GlobalSettings
{
    // General
    public Dictionary<string, string> ApiKeys { get; set; } = [];

    /// <summary>
    /// The name of the site. Views and emails may show it. The installer asks for it on an empty database.
    /// When the database already has pages, a name stored here is kept; if none is stored, the root page's
    /// name is saved (Roadmap D500).
    /// </summary>
    public string? SiteName { get; set; }

    /// <summary>
    /// The culture (for example <c>en-GB</c>) of pages that have no language of their own, on themselves, an
    /// ancestor or their domain. When empty those pages use <c>Zauber:AdminDefaultLanguage</c>, as they did before
    /// this setting existed.
    /// </summary>
    public string? DefaultLanguage { get; set; }
    
    // Media    
    public long MaxUploadFileSizeInBytes { get; set; } = 5242880;
    public int MaxImageSizeInPixels { get; set; } = 2500;
    // Note: .svg is intentionally excluded from defaults. SVG files can carry inline
    // <script> and event handlers; serving them same-origin as /admin makes them a
    // stored-XSS vector against admins. Operators who need SVG support can opt in
    // explicitly via GlobalSettings.AllowedFileTypes.
    public List<string> AllowedFileTypes { get; set; } =
    [
        // Images
        ".jpg", ".jpeg", ".png", ".gif", ".webp", ".ico",

        // Documents (safer formats)
        ".pdf", ".txt",

        // Video
        ".mp4", ".webm",

        // Audio
        ".mp3", ".wav", ".ogg"
    ];
    
    // Identity
    public List<string> AllowedAdminIpAddress { get; set; } = [];
    public List<string> AdminEmailAddresses { get; set; } = [];

    /// <summary>
    /// Whether anyone can create an account, on the registration page or with a first social sign-in. The same
    /// accounts sign in to the admin; a new one gets the starting role, which opens no section. Off means the
    /// page answers 404 and the link on the login page is hidden. A site that existed before this setting keeps
    /// registration on. The installer asks on an empty database, and suggests off. A database that already has
    /// pages is not asked, and the stored value stays (Roadmap D500).
    /// </summary>
    public bool AllowRegistration { get; set; } = true;
}