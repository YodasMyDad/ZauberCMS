using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;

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
    /// text is the catalog's question (a satellite may hold only a site's other resources). An assembly with no
    /// file of its own (a single-file publish bundles it with its satellites, ZA-333) asks the runtime instead.
    /// </summary>
    [UnconditionalSuppressMessage("SingleFile", "IL3000:Avoid accessing Assembly file path when publishing as a single file",
        Justification = "An empty Location (a single-file bundle) is handled: the satellites are probed (ZA-333)")]
    public IEnumerable<CultureInfo> SatelliteCultures() => assembly.IsDynamic ? [] : SatelliteCultures(assembly.Location);

    /// <summary>The cultures, given where the assembly's file is (empty: none of its own).</summary>
    internal IEnumerable<CultureInfo> SatelliteCultures(string location)
    {
        if (string.IsNullOrEmpty(location))
        {
            return ProbeSatelliteCultures(assembly);
        }

        var directory = Path.GetDirectoryName(location);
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

    /// <summary>
    /// The cultures the runtime finds a satellite of <paramref name="source"/> for, asking it for each culture .NET
    /// knows: for an assembly without a folder to look in, such as one bundled in a single-file publish, whose
    /// satellites are in the bundle too (ZA-333). Run once per assembly (the catalog keeps the result).
    /// </summary>
    internal static List<CultureInfo> ProbeSatelliteCultures(Assembly source)
    {
        var cultures = new List<CultureInfo>();
        foreach (var culture in CultureInfo.GetCultures(CultureTypes.AllCultures))
        {
            if (culture.Name.Length == 0)
            {
                continue;
            }

            try
            {
                source.GetSatelliteAssembly(culture);
                cultures.Add(culture);
            }
            catch (Exception ex) when (ex is FileNotFoundException or FileLoadException or BadImageFormatException)
            {
                // No satellite for this culture (or one that cannot be loaded, which Load logs if it is asked for)
            }
        }

        return cultures;
    }
}
