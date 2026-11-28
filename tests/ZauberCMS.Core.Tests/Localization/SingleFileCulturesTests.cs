using Microsoft.Extensions.Logging.Abstractions;
using ZauberCMS.Core.Localization;

namespace ZauberCMS.Core.Tests.Localization;

/// <summary>
/// ZA-333: a single-file publish bundles the assemblies and their satellites, so an assembly has no file of its own
/// (<c>Location</c> is empty) and there are no culture folders beside it: the admin languages (D181) were the default
/// and English only. Such an assembly's cultures are found by asking the runtime for each satellite.
/// </summary>
public class SingleFileCulturesTests
{
    [Fact]
    public void ZA333_asking_the_runtime_finds_the_same_cultures_as_the_folders_beside_the_assembly()
    {
        // This assembly has ZauberText translations into fr, fr-CA and pl (satellites fr/, fr-CA/, pl/)
        var assembly = typeof(SingleFileCulturesTests).Assembly;
        var fromFolders = new AssemblyTextLayer(assembly, NullLogger.Instance, CldrPluralRules.Shared)
            .SatelliteCultures().Select(c => c.Name).Order(StringComparer.Ordinal).ToList();

        var probed = AssemblyTextLayer.ProbeSatelliteCultures(assembly)
            .Select(c => c.Name).Order(StringComparer.Ordinal).ToList();

        Assert.Contains("fr", probed);
        Assert.Contains("fr-CA", probed);
        Assert.Contains("pl", probed);
        Assert.Equal(fromFolders, probed);
    }

    [Fact]
    public void ZA333_an_assembly_without_a_file_of_its_own_still_lists_its_satellites_cultures()
    {
        // A single-file bundle's assembly has no Location: no folder beside it to look in. The runtime still loads
        // its satellites, so the layer asks it
        var layer = new AssemblyTextLayer(typeof(SingleFileCulturesTests).Assembly, NullLogger.Instance, CldrPluralRules.Shared);

        var cultures = layer.SatelliteCultures(location: string.Empty).Select(c => c.Name).ToList();

        Assert.Contains("fr", cultures);
        Assert.Contains("pl", cultures);
    }

    [Fact]
    public void ZA333_an_assembly_without_satellites_has_no_cultures()
    {
        // ZauberCMS.Core ships English only: its text files have no culture
        Assert.Empty(AssemblyTextLayer.ProbeSatelliteCultures(typeof(ZauberText).Assembly));
    }
}
