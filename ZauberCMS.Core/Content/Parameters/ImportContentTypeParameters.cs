namespace ZauberCMS.Core.Content.Parameters;

/// <summary>A content type package to import (<c>IContentService.ImportContentTypeAsync</c>).</summary>
public class ImportContentTypeParameters
{
    /// <summary>The package, as <c>ExportContentTypeAsync</c> writes it.</summary>
    public string Json { get; set; } = string.Empty;

    /// <summary>
    /// Whether an import over a type the site has may delete content: the values (and drafts' values) of the
    /// properties the site's type has and the package does not, and the blocks they hold (Roadmap RB.5). Off by
    /// default: such an import is refused, and its result says what it would delete. Properties are matched by alias,
    /// so a property renamed on the site since the package was made counts as one the package does not have.
    /// </summary>
    public bool AllowRemovals { get; set; }
}
