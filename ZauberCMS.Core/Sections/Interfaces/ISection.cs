namespace ZauberCMS.Core.Sections.Interfaces;

public interface ISection
{
    string Name { get; }
    string Alias { get; }
    string IndexUrl { get; }
    int SortOrder { get; }

    /// <summary>
    /// The section's icon, a Material Symbols name (<c>photo_library</c>), shown on its tile in the admin's navigation
    /// drawer at 768px and below, beside its name. A section that sets none shows <c>apps</c>.
    /// </summary>
    string Icon => "apps";
}
