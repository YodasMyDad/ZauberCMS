using System.Text.Json;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Core.Content.Models;

public class ContentTypePackage
{
    public ContentTypeExport Type { get; set; } = new();
    public List<ContentExport> RootContents { get; set; } = new();

    /// <summary>
    /// The package in <paramref name="json"/>, as <c>IContentService.ExportContentTypeAsync</c> writes it; null for text
    /// that isn't JSON, or JSON that isn't a package: no type, a type with neither a name nor an alias, a tab with no
    /// name, or a property with neither an alias nor a name. A list the file gives as <c>null</c> is read as empty and
    /// a <c>null</c> in a list is left out, so the import never meets one (ZA-1282). The import refuses a file it can't
    /// read with <c>content_importInvalidJson</c>, and the admin's import panel reads a chosen file with it (UI redesign
    /// R5.18, ZA-1150).
    /// </summary>
    public static ContentTypePackage? Read(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            var package = JsonSerializer.Deserialize<ContentTypePackage>(json);
            return package?.Type is { } type &&
                   (!string.IsNullOrWhiteSpace(type.Alias) || !string.IsNullOrWhiteSpace(type.Name)) &&
                   Tidy(package)
                ? package
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>The number of pages the package holds, its root pages and every page below them.</summary>
    internal int PageCount() => CountPages(RootContents);

    private static int CountPages(List<ContentExport> pages) => pages.Sum(page => 1 + CountPages(page.Children));

    // System.Text.Json writes an explicit null over a list's initialiser: each list is made empty, a null in one dropped.
    // False for what an import can't take: a tab with no name (its alias is made from it), a property with neither
    // an alias nor a name (its values are matched by them)
    private static bool Tidy(ContentTypePackage package)
    {
        var type = package.Type;
        type.AvailableContentViews = Strings(type.AvailableContentViews);
        type.AllowedChildContentTypeAliases = Strings(type.AllowedChildContentTypeAliases);
        type.CompositionAliases = Strings(type.CompositionAliases);
        type.Tabs = [.. (type.Tabs ?? []).Where(tab => tab != null)];
        type.ContentProperties = [.. (type.ContentProperties ?? []).Where(property => property != null)];
        package.RootContents = Pages(package.RootContents);
        return type.Tabs.All(tab => !string.IsNullOrWhiteSpace(tab.Name)) &&
               type.ContentProperties.All(p => !string.IsNullOrWhiteSpace(p.Alias) || !string.IsNullOrWhiteSpace(p.Name));
    }

    private static List<string> Strings(List<string>? values) =>
        [.. (values ?? []).Where(value => !string.IsNullOrWhiteSpace(value))];

    private static List<ContentExport> Pages(List<ContentExport>? pages)
    {
        var tidied = (pages ?? []).Where(page => page != null).ToList();
        foreach (var page in tidied)
        {
            page.PropertyData ??= new Dictionary<string, string>();
            page.Children = Pages(page.Children);
        }

        return tidied;
    }
}

public class ContentTypeExport
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Alias { get; set; } = string.Empty;
    public string Icon { get; set; } = "description";
    public bool IsElementType { get; set; }

    /// <summary>The element type's block label template; empty for none. Null in a package made before it existed:
    /// an import then keeps the type's own.</summary>
    public string? BlockLabel { get; set; }
    public bool AllowAtRoot { get; set; }
    public bool EnableListView { get; set; }
    public bool IncludeChildren { get; set; }
    public List<string> AvailableContentViews { get; set; } = new();
    public List<string> AllowedChildContentTypeAliases { get; set; } = new();
    public List<Tab> Tabs { get; set; } = new();
    public List<PropertyType> ContentProperties { get; set; } = new();
    public string ParentAlias { get; set; } = string.Empty;
    public bool IsFolder { get; set; }
    public bool IsComposition { get; set; }
    public List<string> CompositionAliases { get; set; } = new();
    public string MediaIdAsString { get; set; } = string.Empty;
}

public class ContentExport
{
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string ContentTypeAlias { get; set; } = string.Empty;
    public bool Published { get; set; }
    public bool Deleted { get; set; }
    public bool HideFromNavigation { get; set; }
    public string InternalRedirectIdAsString { get; set; } = string.Empty; // Will need handling on import
    public int SortOrder { get; set; }
    public string ViewComponent { get; set; } = string.Empty;
    public string LanguageIsoCode { get; set; } = string.Empty;
    public Dictionary<string, string> PropertyData { get; set; } = new(); // Key: PropertyType Alias, Value: serialized value
    public List<ContentExport> Children { get; set; } = new();
}
