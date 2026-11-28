using System.Globalization;

namespace ZauberCMS.Core.Localization;

// Which cultures the layers translate into: the admin languages a back-office user may choose (Roadmap D181)
internal sealed partial class ZauberTextCatalog
{
    private IReadOnlyList<CultureInfo>? _cultures;

    /// <summary>
    /// Every culture a layer has ZauberCMS text in, other than the neutral files: a satellite assembly
    /// (<c>fr/MySite.resources.dll</c>) with at least one <see cref="ZauberText.ResourceFolder"/> file. Found once.
    /// </summary>
    public IReadOnlyList<CultureInfo> Cultures() =>
        _cultures ??= _layers
            .SelectMany((layer, index) => (layer as AssemblyTextLayer)?.SatelliteCultures()
                .Where(culture => Table(index, culture).Count > 0) ?? [])
            .DistinctBy(culture => culture.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
}

internal sealed partial class AssemblyTextLayer
{
    /// <summary>
    /// The cultures this assembly has a satellite assembly for: the folders beside it named for a culture .NET knows
    /// that hold <c>&lt;Assembly&gt;.resources.dll</c>, where the runtime looks for them. Whether one has ZauberCMS
    /// text is the catalog's question (a satellite may hold only a site's other resources).
    /// </summary>
    public IEnumerable<CultureInfo> SatelliteCultures()
    {
        if (assembly.IsDynamic)
        {
            return [];
        }

        var location = assembly.Location;
        var directory = string.IsNullOrEmpty(location) ? AppContext.BaseDirectory : Path.GetDirectoryName(location);
        var file = assembly.GetName().Name + ".resources.dll";
        string[] folders;
        try
        {
            folders = string.IsNullOrEmpty(directory) ? [] : Directory.GetDirectories(directory);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }

        var cultures = new List<CultureInfo>();
        foreach (var folder in folders)
        {
            var name = Path.GetFileName(folder);
            CultureInfo culture;
            try
            {
                culture = CultureInfo.GetCultureInfo(name, predefinedOnly: true);
            }
            catch (CultureNotFoundException)
            {
                continue;
            }

            if (culture.Name.Length != 0 && File.Exists(Path.Combine(folder, file)))
            {
                cultures.Add(culture);
            }
        }

        return cultures;
    }
}
