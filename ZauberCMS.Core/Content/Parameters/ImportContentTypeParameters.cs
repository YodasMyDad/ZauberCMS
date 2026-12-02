namespace ZauberCMS.Core.Content.Parameters;

/// <summary>A content type package to import (<c>IContentService.ImportContentTypeAsync</c>).</summary>
public class ImportContentTypeParameters
{
    /// <summary>The package, as <c>ExportContentTypeAsync</c> writes it.</summary>
    public string Json { get; set; } = string.Empty;

    /// <summary>
    /// Whether a package whose alias a type on the site already has updates that type. Off by default: such an import
    /// is refused, naming the type and where it is (<c>content_importAliasExists</c>), as Umbraco's import of a new type
    /// refuses one that exists (UI redesign R5.18, RV-370; before v5 every import over an alias updated the type). On,
    /// the type keeps the ids of the tabs and properties it has (matched by alias), and <see cref="AllowRemovals"/>
    /// decides whether the update may delete content.
    /// </summary>
    public bool UpdateExisting { get; set; }

    /// <summary>
    /// With <see cref="UpdateExisting"/>, whether an import over a type the site has may delete content: the values (and drafts' values) of the
    /// properties the site's type has and the package does not, and the blocks they hold (Roadmap RB.5). Off by
    /// default: such an import is refused, and its result says what it would delete. Properties are matched by alias,
    /// so a property renamed on the site since the package was made counts as one the package does not have.
    /// </summary>
    public bool AllowRemovals { get; set; }

    /// <summary>
    /// Whether the package's pages (<see cref="Models.ContentTypePackage.RootContents"/>, written by
    /// <c>ExportContentTypeAsync(alias, includeContent: true)</c>) are imported with the type. Off by default: the type
    /// is imported alone, as Umbraco's document type import brings in the type and never content, and the result says
    /// how many pages were left out (a warning, <c>content_importPagesLeftOut</c>). The admin's import panel never sets
    /// it, so a user who may open Structure can't create pages through it (UI redesign p5f, ZA-1280, RV-450). Code that
    /// imports a site's pages with their type sets it; the caller checks the user may create content (Roadmap D27).
    /// </summary>
    public bool IncludeContent { get; set; }
}
